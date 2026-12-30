using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Core.Tour;
using WorldTour.Game;
using WorldTour.Game.Audio;
using WorldTour.Game.Ui;
using WorldTour.World.Gameplay;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Gift
{
    /// <summary>
    /// Stage 12X.2 (XMASHOME): the free Christmas present under the big tree. While the season is on and this save has not opened it (<see cref="XmasGiftRules"/>), a wrapped present stands at the
    /// marker <c>Xmas12_GiftSpot</c> of the overlay scene (our own mesh, Resources/Xmas12Gift/Xmas12_Gift). She walks up to it (1.5 m), presses E beside it (2.4 m) or clicks it; a small card with one
    /// kind line and an "open" button comes up; opening gives her the Santa hat and Bellatrix the red bow (saved at once, once per save) and a second card offers to wear them now.
    /// Season off, or already given: no present. Made by itself like the gremlin hunt, only in a build that has the overlay scene.
    /// It also tells <see cref="HomeCatalogue.SeasonOn"/> whether the season is on (Core cannot see it), so the home goods list shows the Christmas furniture in season only.
    /// Log lines: <c>WT_XMAS gift given</c>, <c>WT_XMAS gift skip reason=given|off</c>, <c>WT_XMAS gift present at=x:z</c>, <c>WT_XMAS gift worn n=</c>.
    /// Test hook (only with ?wt_test): SendMessage('WorldGame','TestXmas','gift:reset'|'gift:where'|'gift:spot'|'buy:&lt;id&gt;').
    /// </summary>
    public sealed class Xmas12Gift : MonoBehaviour
    {
        public const string ObjectName = "Xmas12Gift", MarkerName = "Xmas12_GiftSpot", PresentResource = "Xmas12Gift/Xmas12_Gift";
        /// <summary>Walking this close to the present opens the card by itself.</summary>
        public const float AutoRange = 1.5f;
        /// <summary>Close enough for E (or a click that does not need a walk).</summary>
        public const float TalkRange = 2.4f;
        /// <summary>Where the present stands when the overlay scene has no marker (south of the big tree, at the edge of its skirt).</summary>
        public static readonly Vector3 FallbackSpot = new Vector3(27f, 0f, -1.9f);

        public static Xmas12Gift Instance { get; private set; }

        WorldGame _game;
        WorldUi _ui;
        Scene _overlay;
        Transform _present, _lid, _bow, _glow;
        Vector3 _presentBase, _lidBase, _bowBase, _glowScale;
        Material[] _bowMats;
        bool _bound, _setupRunning, _card, _opening;
        bool _pending;
        bool _block;            // she closed the card with "later": no auto open until she has left it
        float _t, _openT;
        float _nextWhere;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; HomeCatalogue.SeasonOn = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            if (UnityEngine.Object.FindFirstObjectByType<PlayerController>() == null) return;   // only the 3D world
            if (!Application.CanStreamedLevelBeLoaded(Season12.OverlayScene)) return;           // builds without the season overlay: nothing at all
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            go.AddComponent<Xmas12Gift>();
        }

        void Awake()
        {
            Instance = this;
            Xmas12Bridge.TestHook = TestCommand;
            HomeCatalogue.SeasonOn = Season12.Active;
        }

        void OnEnable() { SceneManager.sceneLoaded += OnLoaded; Season12.Changed += OnSeason; }
        void OnDisable() { SceneManager.sceneLoaded -= OnLoaded; Season12.Changed -= OnSeason; }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (Xmas12Bridge.TestHook == (Func<string, bool>)TestCommand) Xmas12Bridge.TestHook = null;
        }

        /// <summary>The season came on or went off: the home goods follow it.</summary>
        void OnSeason() { HomeCatalogue.SeasonOn = Season12.Active; }

        static bool TestMode { get { return WorldGame.TestMode; } }
        static string F(float v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }
        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        // ---------- the overlay comes and goes ----------

        void Start()
        {
            if (SceneManager.GetActiveScene().name == Season12.HubScene) StartCoroutine(CheckSeasonOff());   // the game opened straight on the hub
        }

        /// <summary>With the season off the overlay never loads, so nothing else would say so: a few seconds after the hub loads (the season is decided by then) WT_XMAS gift skip reason=off.</summary>
        IEnumerator CheckSeasonOff()
        {
            float waited = 0f;
            while (!Season12.Resolved && waited < 6f) { waited += Time.unscaledDeltaTime; yield return null; }
            for (float t = 0f; t < 2.5f; t += Time.unscaledDeltaTime) yield return null;
            HomeCatalogue.SeasonOn = Season12.Active;
            if (!Season12.Active && SceneManager.GetActiveScene().name == Season12.HubScene) Debug.Log("WT_XMAS gift skip reason=" + XmasGiftRules.SkipOff);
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
            if (mode == LoadSceneMode.Single) Forget();   // the overlay unloads with the hub: the present in it is gone
        }

        void Forget()
        {
            _present = null; _lid = null; _bow = null; _glow = null; _bowMats = null;
            _card = false; _opening = false; _pending = false; _block = false;
            if (_ui != null) _ui.SetPin("xmas_gift", "", Vector2.zero, false);
        }

        IEnumerator SetupWhenReady()
        {
            _setupRunning = true;
            float waited = 0f;
            while (waited < 20f && (WorldGame.Instance == null || WorldGame.Instance.Player == null || !WorldGame.Instance.OnHub)) { waited += Time.unscaledDeltaTime; yield return null; }
            _setupRunning = false;
            if (WorldGame.Instance == null || !_overlay.IsValid() || !_overlay.isLoaded) yield break;
            yield return null;
            HomeCatalogue.SeasonOn = Season12.Active;
            Apply();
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

        // ---------- the present ----------

        /// <summary>Makes the scene match the save: the present is under the tree when it is due, and not otherwise.</summary>
        void Apply()
        {
            if (!TryBind() || World == null) return;
            string why = XmasGiftRules.SkipReason(World, Season12.Active);
            if (why != null)
            {
                if (_present != null) { Destroy(_present.gameObject); _present = null; }
                Debug.Log("WT_XMAS gift skip reason=" + why);
                return;
            }
            if (_present == null) SpawnPresent();
            if (_present != null) Debug.Log("WT_XMAS gift present at=" + F(_present.position.x) + ":" + F(_present.position.z) + " marker=" + (GameObject.Find(MarkerName) != null ? 1 : 0));
        }

        Vector3 SpotOf()
        {
            GameObject marker = GameObject.Find(MarkerName);
            Vector3 p = marker != null ? marker.transform.position : FallbackSpot;
            return p;
        }

        void SpawnPresent()
        {
            GameObject prefab = Resources.Load<GameObject>(PresentResource);
            GameObject go = prefab != null ? Instantiate(prefab) : Fallback();
            go.name = "Xmas12_Gift";
            go.transform.position = SpotOf();
            go.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
            if (_overlay.IsValid() && _overlay.isLoaded) SceneManager.MoveGameObjectToScene(go, _overlay);
            _present = go.transform;
            _presentBase = _present.position;
            _lid = _present.Find("Lid"); _bow = _present.Find("Bow"); _glow = _present.Find("Glow");
            if (_lid != null) _lidBase = _lid.localPosition;
            if (_bow != null) { _bowBase = _bow.localPosition; var r = _bow.GetComponentInChildren<Renderer>(); if (r != null) _bowMats = r.sharedMaterials; }
            if (_glow != null) _glowScale = _glow.localScale;
            _opening = false; _block = false; _t = 0f;
        }

        /// <summary>A plain red cube with a gold cross when the prefab is missing from the build.</summary>
        static GameObject Fallback()
        {
            var root = new GameObject("Xmas12_Gift");
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(box.GetComponent<Collider>());
            box.transform.SetParent(root.transform, false); box.transform.localPosition = new Vector3(0f, 0.35f, 0f); box.transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);
            return root;
        }

        void Update()
        {
            if (_present == null || !TryBind()) return;
            _t += Time.unscaledDeltaTime;
            Animate();
            if (TestMode && Time.unscaledTime >= _nextWhere && !_opening) { _nextWhere = Time.unscaledTime + 0.4f; try { LogTarget(); } catch (System.Exception) { Debug.Log("WT_TARGETS_SKIP xmas"); } }
            if (_opening) return;
            if (_card) { HidePin(); return; }
            if (!_game.IsFree || _game.Player == null) { HidePin(); return; }
            Vector3 p = _game.Player.transform.position;
            float d = Flat(p, _presentBase);
            if (_block && d > 3.2f) _block = false;
            if (d <= TalkRange)
            {
                Vector3 a0 = _game.Cam != null ? _game.Cam.WorldToScreenPoint(_presentBase + Vector3.up * 1.1f) : Vector3.zero;
                WorldInput.OfferE("present", d, "open present", new Vector2(a0.x, a0.y), false);   // 12.5 part 3: the one E arbiter
            }
            ShowPin(d);
            Keyboard kb = Keyboard.current;
            bool e = kb != null && kb.eKey.wasPressedThisFrame;
            if (d <= TalkRange && e && WorldInput.EWins("present")) { OpenCard(); return; }
            if (d <= AutoRange && !_block && !_game.Player.HasTarget) { OpenCard(); return; }
            if (_pending)
            {
                if (d <= TalkRange - 0.2f) { _pending = false; OpenCard(); return; }
                if (!_game.Player.HasTarget) { _pending = false; if (d <= TalkRange + 1.5f) OpenCard(); }
            }
        }

        void Animate()
        {
            if (_present == null) return;
            if (_opening)
            {
                _openT += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(_openT / 1.1f);
                if (_lid != null) { _lid.localPosition = _lidBase + Vector3.up * (0.7f * Mathf.Sin(k * Mathf.PI * 0.5f)); _lid.localRotation = Quaternion.Euler(0f, k * 360f, k * 25f); }
                if (_bow != null) { _bow.localPosition = _bowBase + Vector3.up * (0.7f * Mathf.Sin(k * Mathf.PI * 0.5f)); }
                _present.localScale = Vector3.one * (k < 0.5f ? 1f + 0.12f * k : Mathf.Max(0f, 1.06f - (k - 0.5f) * 2.12f));
                if (_glow != null) _glow.localScale = _glowScale * (1f + k * 2.2f);
                if (_openT >= 1.15f) { Destroy(_present.gameObject); _present = null; _opening = false; }
                return;
            }
            // idle: a gentle bob, a slow turn, a glow that breathes, so it reads from across the plaza
            float bob = Mathf.Sin(_t * 2.2f) * 0.045f;
            _present.position = _presentBase + Vector3.up * (0.06f + bob);
            _present.rotation = Quaternion.Euler(0f, 200f + Mathf.Sin(_t * 0.7f) * 14f, 0f);
            if (_glow != null) _glow.localScale = _glowScale * (1f + 0.12f * Mathf.Sin(_t * 3f));
            if (_bow != null) _bow.localRotation = Quaternion.Euler(0f, Mathf.Sin(_t * 1.6f) * 12f, 0f);
        }

        void HidePin() { if (_ui != null) _ui.SetPin("xmas_gift", "", Vector2.zero, false); }

        void ShowPin(float d)
        {
            Camera cam = _game.Cam;
            if (cam == null || d > 10f) { HidePin(); return; }
            Vector3 sp = cam.WorldToScreenPoint(_presentBase + Vector3.up * 1.1f);
            bool show = sp.z > 0f && sp.x > 120f && sp.x < Screen.width - 120f && sp.y > 60f && sp.y < Screen.height - 110f;
            _ui.SetPin("xmas_gift", d <= TalkRange ? WorldInput.EText("present", XmasGiftRules.PinFar) : XmasGiftRules.PinFar, sp, show);
        }

        bool OnClick(Vector2 screen)
        {
            if (_present == null || _game == null || !_game.IsFree || _game.Cam == null || _card || _opening) return false;
            Camera cam = _game.Cam;
            Vector3 s0 = cam.WorldToScreenPoint(_presentBase + Vector3.up * 0.3f), s1 = cam.WorldToScreenPoint(_presentBase + Vector3.up * 0.8f);
            if (s0.z <= 0f) return false;
            float d = Mathf.Min(Vector2.Distance(screen, s0), Vector2.Distance(screen, s1));
            if (d > Screen.height * 0.09f || WorldInput.PersonNearer(screen, d)) return false;
            _block = false;
            if (Flat(_game.Player.transform.position, _presentBase) <= TalkRange - 0.2f) { OpenCard(); return true; }
            _pending = true;
            Vector3 from = _game.Player.transform.position, to = _presentBase;
            Vector3 dir = from - to; dir.y = 0f; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.back;
            _game.Player.WalkTo(to + dir * 1.4f);
            return true;
        }

        // ---------- the cards ----------

        void OpenCard()
        {
            if (_present == null || _card || _opening || !_game.IsFree || World == null) return;
            _pending = false; _card = true;
            HidePin();
            _game.BeginCard();
            var buttons = new List<DialogButton>
            {
                new DialogButton { Label = XmasGiftRules.CardOpen, OnClick = OnOpen },
                new DialogButton { Label = XmasGiftRules.WearLater, Ghost = true, OnClick = OnLater, OnEscape = OnLater },
            };
            _ui.OpenDialog(XmasGiftRules.CardWho, XmasGiftRules.CardLine, null, buttons, null);
        }

        void OnLater()
        {
            _card = false; _block = true;
            _game.EndCard();
        }

        void OnOpen()
        {
            if (Boot.Store == null || World == null) { _card = false; _game.EndCard(); return; }
            bool ok = XmasGiftRules.Open(Boot.Store.Blob, World, Season12.Active);
            _game.FlushWorld();
            Debug.Log("WT_XMAS gift given ok=" + (ok ? 1 : 0) + " hat=" + XmasGiftRules.HatId + " bow=" + XmasGiftRules.BowId + " known=" + (XmasGiftRules.ItemsKnown ? 1 : 0));
            Sfx.Play(SfxId.StrumBig);
            _opening = true; _openT = 0f;
            var buttons = new List<DialogButton>
            {
                new DialogButton { Label = XmasGiftRules.WearYes, OnClick = OnWear },
                new DialogButton { Label = XmasGiftRules.WearLater, Ghost = true, OnClick = OnNoWear, OnEscape = OnNoWear },
            };
            _ui.OpenDialog(XmasGiftRules.OpenedWho, XmasGiftRules.OpenedLine, XmasGiftRules.OpenedSub, buttons, null);
        }

        void OnWear()
        {
            int n = XmasGiftRules.WearNow(Boot.Store.Blob);
            _game.FlushWorld();
            WorldShop shop = WorldShop.Instance;
            if (n > 0 && shop != null && shop.Rig != null) shop.Rig.Apply(AvatarRules.Look(Boot.Store.Blob));
            Debug.Log("WT_XMAS gift worn n=" + n);
            _card = false;
            _game.EndCard();
        }

        void OnNoWear()
        {
            Debug.Log("WT_XMAS gift worn n=0 later=1");
            _card = false;
            _game.EndCard();
        }

        // ---------- tests ----------

        void LogTarget()
        {
            Camera cam = _game != null ? _game.Cam : null;
            if (cam == null || _present == null) return;
            Vector3 s = cam.WorldToScreenPoint(_presentBase + Vector3.up * 0.5f);
            Debug.Log("WT_XMAS_TARGET " + Mathf.RoundToInt(s.x).ToString(CultureInfo.InvariantCulture) + ":" + Mathf.RoundToInt(Screen.height - s.y).ToString(CultureInfo.InvariantCulture) + ":" + (s.z > 0f ? "on" : "off"));
        }

        bool TestCommand(string cmd)
        {
            if (!TestMode || _game == null) return false;
            if (cmd == "gift:where") { LogWhere(); return true; }
            if (Boot.Store == null || World == null) return false;
            if (cmd == "gift:reset")
            {
                XmasGiftRules.Reset(Boot.Store.Blob, World);
                _game.FlushWorld();
                if (_present != null) { Destroy(_present.gameObject); _present = null; }
                _card = false; _opening = false;
                if (_overlay.IsValid() && _overlay.isLoaded) Apply();
                Debug.Log("WT_XMAS_TEST gift reset given=" + (World.XmasGift ? 1 : 0));
                return true;
            }
            if (cmd == "gift:spot")
            {
                if (_present == null || _game.Player == null || !_game.IsFree) { Debug.Log("WT_XMAS_SPOT missing=1"); return false; }
                _block = false;
                Vector3 g = _presentBase, from = _game.Player.transform.position;
                Vector3 away = g - FallbackTree(); away.y = 0f; away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back;
                Vector3 at = g + away * 3.2f;
                for (int k = 0; k < 16; k++)
                {
                    Vector3 d = Quaternion.Euler(0f, k * 22.5f * (k % 2 == 0 ? 1 : -1), 0f) * away;
                    Vector3 q = g + d * 3.0f; q.y = 0f;
                    if (!Obstacle.IsBlocked(q, 0.4f)) { at = q; break; }
                }
                _game.Player.StopWalking();
                _game.Player.Place(at);
                _pending = false;
                Debug.Log("WT_XMAS_SPOT gift=" + F(g.x) + ":" + F(g.z) + " player=" + F(at.x) + ":" + F(at.z));
                return true;
            }
            if (cmd.StartsWith("buy:", StringComparison.Ordinal)) return TestBuy(cmd.Substring(4));
            return false;
        }

        static Vector3 FallbackTree() { GameObject t = GameObject.Find("XmasTree"); return t != null ? new Vector3(t.transform.position.x, 0f, t.transform.position.z) : new Vector3(27f, 0f, 1.5f); }

        /// <summary>buy:&lt;id&gt;: tops up the coins when she is short (test only), buys the wardrobe item or the home piece by the game's own rules, and puts a worn item on her.</summary>
        bool TestBuy(string id)
        {
            SaveBlob b = Boot.Store.Blob;
            AvatarItem it = AvatarCatalogue.ById(id);
            HomePiece p = HomeCatalogue.ById(id);
            long price = it != null ? it.Price : p != null ? p.Price : -1;
            if (price < 0) { Debug.Log("WT_XMAS_BUY id=" + id + " ok=0 unknown=1"); return false; }
            long before = CoinRules.Coins(b);
            if (before < price) b.Fans.Coins += price - before;
            bool ok = it != null ? BoutiqueRules.Buy(b, id, 0, 0).Ok : HomeRules.Buy(b, id);
            _game.FlushWorld();
            WorldShop shop = WorldShop.Instance;
            if (ok && it != null && shop != null && shop.Rig != null) shop.Rig.Apply(AvatarRules.Look(b));
            Debug.Log("WT_XMAS_BUY id=" + id + " ok=" + (ok ? 1 : 0) + " price=" + price + " coins=" + CoinRules.Coins(b));
            return ok;
        }

        void LogWhere()
        {
            Vector3 pl = _game.Player != null ? _game.Player.transform.position : Vector3.zero;
            var sb = new System.Text.StringBuilder("WT_XMAS_WHERE");
            sb.Append(" present=").Append(_present != null ? F(_presentBase.x) + ":" + F(_presentBase.z) : "none");
            sb.Append(" player=").Append(F(pl.x)).Append(':').Append(F(pl.z));
            sb.Append(" gift=").Append(World != null && World.XmasGift ? 1 : 0);
            sb.Append(" season=").Append(Season12.Active ? 1 : 0);
            sb.Append(" card=").Append(_card ? 1 : 0);
            Debug.Log(sb.ToString());
        }
    }
}
