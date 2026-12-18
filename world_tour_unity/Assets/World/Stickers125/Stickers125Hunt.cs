using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using WorldTour.Core.Progress;
using WorldTour.Game;
using WorldTour.Game.Audio;
using WorldTour.Game.Meta;
using WorldTour.Game.Ui;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Stickers125
{
    /// <summary>
    /// Stage 12.5 (STICKERS): the hidden stickers in the neighborhood hub, the eight venues and (data permitting) the extra streets, from <c>StreamingAssets/stickers125.json</c>. Only made when the switch is on
    /// (<see cref="Stickers125Switch"/>; with it off none of this runs and the file is never read). When a scene is up it puts a small flat decal of each sticker she has NOT found on its wall spot (ten per area),
    /// a little glint blinking now and then so a careful eye can spot it. She takes one by walking near and pressing E (within 2.4 m) or by clicking it (she walks up first); it pops, gives coins and a line, and the
    /// tenth of an area gives that area's gift (once). Everything found is saved in the shared save (<c>stick125</c>, see <see cref="Stickers125Save"/>) and shows in the journal's sticker book pages.
    /// Log lines: WT_STICK125 data / spawn / found / gift / off; test lines WT_STICK125_TARGETS / _WHERE / _VIS.
    /// Test hook (only with ?wt_test): SendMessage('Stickers125','TestStick125', 'reset'|'where'|'find:&lt;area&gt;:&lt;n&gt;'|'vis'|'stand:&lt;n&gt;') and, once WorldGame carries the one-method bridge, 'WorldGame'.
    /// </summary>
    public sealed class Stickers125Hunt : MonoBehaviour
    {
        public const string ObjectName = "Stickers125";
        public const string DataFile = "stickers125.json";
        public const float TalkRange = 2.4f, PendingRange = 2.2f, DecalSize = 0.6f;

        sealed class Live
        {
            public S125Sticker S;
            public Transform T, Glint;
            public MeshRenderer R, GlintR;
            public float Phase;
            public bool Popping;
            public bool GlintOn, Far;   // TOWN2 (Lite only): the glint is drawn only while it twinkles; the decal is not drawn when she is far away
        }

        public static Stickers125Hunt Instance { get; private set; }
        public static Stickers125Data Data { get; private set; }
        /// <summary>What she has found (a copy of the save's <c>stick125</c>, written back on every pick-up).</summary>
        public static Stk125State State { get; private set; } = new Stk125State();
        /// <summary>The area of the open scene ("hub", "coffee", "st_coffee"), or empty when the scene has no stickers (a shop, home).</summary>
        public static string AreaNow { get; private set; } = "";

        WorldGame _game;
        WorldUi _ui;
        Transform _root;
        readonly List<Live> _live = new List<Live>();
        Live _pending;
        readonly List<float> _rx = new List<float>(), _rz = new List<float>(), _rnx = new List<float>(), _rnz = new List<float>();
        readonly List<Live> _rl = new List<Live>();
        bool _bound, _setupRunning, _dataTried, _busy;
        float _nextTargets, _lineUntil;
        Mesh _quad;
        Texture2D _glintTex;
        MaterialPropertyBlock _mpb;
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), BaseColor = Shader.PropertyToID("_BaseColor"), MainTex = Shader.PropertyToID("_MainTex");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; Data = null; State = new Stk125State(); AreaNow = ""; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            if (UnityEngine.Object.FindFirstObjectByType<PlayerController>() == null) return;   // only the 3D world
            if (!Stickers125Switch.On)
            {
                if ((Application.absoluteURL ?? "").IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0) Debug.Log("WT_STICK125 off reason=switch");
                return;
            }
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            go.AddComponent<Stickers125Hunt>();
        }

        void Awake() { Instance = this; Stick125Bridge.TestHook = TestCommand; }
        void OnEnable() { SceneManager.sceneLoaded += OnLoaded; }
        void OnDisable() { SceneManager.sceneLoaded -= OnLoaded; }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (Stick125Bridge.TestHook == (Func<string, bool>)TestCommand) Stick125Bridge.TestHook = null;
            WorldInput.SetClickProbe("sticker", null);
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

        /// <summary>Reads the data text (null or bad = no stickers and a log line) and the save's found list.</summary>
        public static void SetData(string text)
        {
            Stickers125Data d = text != null ? Stickers125Data.Parse(text) : new Stickers125Data();
            if (text == null) d.Problems.Add(DataFile + " is missing from StreamingAssets");
            Data = d;
            foreach (string p in d.Problems) Debug.LogWarning("[stickers125] " + p);
            Debug.Log("WT_STICK125 data areas=" + d.Areas.Count + " stickers=" + d.TotalStickers + " problems=" + d.Problems.Count);
            Stickers125Book.Install(d);
            ReloadState();
        }

        static void ReloadState()
        {
            if (Boot.Store != null && Boot.Store.Blob != null) State = Stickers125Save.Read(Boot.Store.Blob);
        }

        void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            Forget();
            if (!_setupRunning) StartCoroutine(SetupWhenReady(scene));
        }

        void Forget()
        {
            _pending = null; _root = null; AreaNow = "";
            _live.Clear();
            if (_ui != null) { _ui.SetPin("stk125_near", "", Vector2.zero, false); _ui.SetPin("stk125_line", "", Vector2.zero, false); }
            _lineUntil = 0f;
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

        // ---------- the sticker book button ----------

        RoundIconButton _bookBtn;
        TextMeshProUGUI _bookLbl;
        bool _bookOpen;
        string _bookLblText = "";

        /// <summary>A round button under the sound button (top right) while she is somewhere with stickers: opens the journal at this area's sticker page.</summary>
        void ShowBook(bool show)
        {
            if (_bookBtn == null)
            {
                if (!show || _ui == null || _ui.Hud == null || Data == null || Data.Areas.Count == 0) return;
                _bookBtn = RoundIconButton.Create(_ui.Hud.transform, "Stk125Book");
                var rt = (RectTransform)_bookBtn.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.one;
                rt.anchoredPosition = new Vector2(-Tokens.GutterMin, -(Tokens.GutterMin + Tokens.Tap + 10f));
                Transform ic = _bookBtn.transform.Find("Body/Icon");
                if (ic != null)
                {
                    var img = ic.GetComponent<Image>();
                    foreach (ThemeColor tc in ic.GetComponents<ThemeColor>()) Destroy(tc);
                    img.sprite = Stickers125Switch.Art(Data.Areas[0].Stickers.Count > 0 ? Data.Areas[0].Stickers[0].Design : "");
                    img.color = Color.white;
                    ((RectTransform)ic).sizeDelta = new Vector2(36f, 36f);
                }
                // 12.5 part 3 (adviser): the count sits on a card-coloured pill, as the gremlin counter does; bare ink was unreadable on a dark sky.
                RectTransform pill = WorldTour.Game.Show.ShowUi.Rect("CountPill", rt);
                pill.anchorMin = pill.anchorMax = pill.pivot = new Vector2(1f, .5f);
                pill.anchoredPosition = new Vector2(-Tokens.Tap - 6f, 0f);
                pill.sizeDelta = new Vector2(176f, 36f);
                WorldTour.Game.Show.ShowUi.Panel(pill, ColorRole.Card, 0.92f);
                var lrt = WorldTour.Game.Show.ShowUi.Rect("Count", pill);
                WorldTour.Game.Show.ShowUi.Stretch(lrt, 4f);
                _bookLbl = lrt.gameObject.AddComponent<TextMeshProUGUI>();
                Theme.ApplyFont(_bookLbl, FontRole.BodyBold);
                _bookLbl.fontSize = 22f;
                _bookLbl.alignment = TextAlignmentOptions.Midline;
                _bookLbl.textWrappingMode = TextWrappingModes.NoWrap;
                _bookLbl.raycastTarget = false;
                ThemeColor.Add(lrt.gameObject, ColorRole.Ink);
                _bookBtn.Clicked += () => OpenBook(-1);
            }
            _bookBtn.gameObject.SetActive(show);
            if (show) PaintBookLabel();
        }

        /// <summary>12.5 part 3: the counter (and its button) exist only in an area that has stickers.</summary>
        public static bool HasCounter(S125Area a) { return a != null && a.Stickers != null && a.Stickers.Count > 0; }

        /// <summary>12.5 part 3: the counter's text, empty for an area with no stickers.</summary>
        public static string CounterText(S125Area a, int found) { return HasCounter(a) ? "stickers " + found + "/" + a.Stickers.Count : ""; }

        void PaintBookLabel()
        {
            if (_bookLbl == null || Data == null) return;
            S125Area a = Data.Area(AreaNow);
            string t = CounterText(a, a == null ? 0 : State.Count(a.Id));
            // 15C: a place with no stickers (its area is not one of ours, e.g. a place entered without a scene Apply) shows no empty pill and no button; one with stickers shows both
            if (_bookBtn != null && _bookBtn.gameObject.activeSelf != (t.Length > 0)) _bookBtn.gameObject.SetActive(t.Length > 0);
            if (t == _bookLblText) return;
            _bookLblText = t; _bookLbl.text = t;
        }

        /// <summary>Opens the journal over the world (she stands still meanwhile) at the sticker page of this area, or at page <paramref name="page"/> when it is 0 or more.</summary>
        public bool OpenBook(int page)
        {
            if (_bookOpen || _game == null || _ui == null || !_game.IsFree || Boot.Store == null) return false;
            _game.BeginCard();
            _ui.OpenPanel(1f, false);
            JournalScreen js = JournalScreen.Open(_ui.Stack);
            _bookOpen = true;
            int target = page;
            if (target < 0 && Data != null)
            {
                int first = Stickers125Book.FirstNumber(Boot.Store.Blob), i = 0;
                target = -1;
                foreach (S125Area a in Stickers125Book.Shown(Data)) { if (a.Id == AreaNow) { target = first + i; break; } i++; }
            }
            if (js != null && target >= 0 && target < js.PageCount) js.GoTo(target);
            Debug.Log("WT_STICK125 book open page=" + (js != null ? js.PageNumber : -1) + " pages=" + (js != null ? js.PageCount : 0));
            return true;
        }

        void PollBook()
        {
            if (!_bookOpen) return;
            if (_ui.Stack.Top == _ui.RootScreen || _ui.Stack.Top == null) { _bookOpen = false; _ui.ClosePanel(); _game.EndCard(); Debug.Log("WT_STICK125 book closed"); }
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
            WorldInput.SetClickProbe("sticker", ClickDistance);   // 12.5 part 2: a dog's click handler runs first; a nearer sticker wins (E goes through the arbiter, part 3)
            return true;
        }

        /// <summary>The area of a scene: "hub", a venue id, or "st_&lt;venue&gt;" for a Street125_&lt;venue&gt; scene. Empty for shops, her home and anything else.</summary>
        string AreaOf(Scene scene)
        {
            if (_game == null) return "";
            string n = scene.name ?? "";
            if (n == "Steam15") return Data != null && Data.Area("steam15") != null && WorldTour.World.PlaceBundles.Steam15Town ? "steam15" : "";   // 15D: Brasswick has its own ten (it is entered as an interior, so this comes before that test)
            if (n.StartsWith("Street125_", StringComparison.Ordinal)) return "st_" + n.Substring("Street125_".Length).ToLowerInvariant();   // the street scene is entered as an interior ("street125_<venue>"): this test comes before the interior test
            if (_game.InInterior) return "";
            if (n.StartsWith("Interior", StringComparison.Ordinal) || n.StartsWith("Home", StringComparison.Ordinal)) return "";
            string id = _game.PlaceId ?? "";
            return Data != null && Data.Area(id) != null ? id : "";
        }

        // ---------- what is on show ----------

        void Apply(Scene scene)
        {
            if (!TryBind() || Data == null) { ShowBook(false); return; }   // 12.5 part 3: no data (switch off) means no counter either
            ClearLive();
            ReloadState();
            string area = AreaOf(scene);
            AreaNow = area;
            S125Area a = area.Length > 0 ? Data.Area(area) : null;
            ShowBook(HasCounter(a));   // 12.5 part 3: an area with no stickers shows no "stickers 0/0"
            if (a == null) return;
            if (Stickers125Switch.Set == null || Stickers125Switch.Set.decal == null) { Debug.LogWarning("[stickers125] no sticker set or decal material in this build"); return; }
            var r = new GameObject("Stickers125Root");
            SceneManager.MoveGameObjectToScene(r, scene);
            _root = r.transform;
            if (_quad == null) _quad = MakeQuad();
            if (_glintTex == null) _glintTex = MakeGlint();
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            int n = 0;
            foreach (S125Sticker s in a.Stickers)
            {
                if (State.Has(area, s.N)) continue;
                _live.Add(Make(s));
                n++;
            }
            Debug.Log("WT_STICK125 spawn area=" + area + " n=" + n + " found=" + State.Count(area) + " of " + a.Stickers.Count);
        }

        void ClearLive()
        {
            if (_root != null) Destroy(_root.gameObject);
            _root = null;
            _live.Clear();
            _pending = null;
        }

        static Mesh MakeQuad()
        {
            var m = new Mesh { name = "Stk125Quad" };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 2, 3, 1 };   // faces +Z
            m.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            m.UploadMeshData(true);
            return m;
        }

        /// <summary>A small white four-point twinkle, drawn in code.</summary>
        static Texture2D MakeGlint()
        {
            const int N = 32;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "Stk125Glint", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float ax = Mathf.Abs(dx), ay = Mathf.Abs(dy);
                    float v = Mathf.Max(0f, 1f - (ax + ay) * 1.1f) * 0.5f + Mathf.Max(0f, 1f - Mathf.Max(ax * 5f + ay * 0.9f, ay * 5f + ax * 0.9f));
                    v = Mathf.Clamp01(v * 1.6f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(v * 255f));
                }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        static readonly Dictionary<Texture, Material> s_liteMats = new Dictionary<Texture, Material>();
        /// <summary>TOWN2 (Lite): the decal material with this picture set on the material itself (shared by every decal of the picture), so the renderer needs no property block.</summary>
        static Material LiteDecalMat(Texture t)
        {
            Material m;
            if (t != null && s_liteMats.TryGetValue(t, out m) && m != null) return m;
            m = new Material(Stickers125Switch.Set.decal) { name = "Stk125_lite_" + (t != null ? t.name : "none") };
            m.SetTexture(BaseMap, t); m.SetTexture(MainTex, t); m.SetColor(BaseColor, Color.white);
            if (t != null) s_liteMats[t] = m;
            return m;
        }

        Live Make(S125Sticker s)
        {
            Sprite sp = Stickers125Switch.Art(s.Design);
            var go = new GameObject("Stk125_" + s.N);
            go.transform.SetParent(_root, false);
            Vector3 n = s.Floor ? Vector3.up : new Vector3(s.Nx, 0f, s.Nz);
            go.transform.position = new Vector3(s.X, s.Y, s.Z) + n * (s.Floor ? 0.03f : 0.014f);
            go.transform.rotation = (s.Floor ? Quaternion.LookRotation(Vector3.up, Vector3.forward) : Quaternion.LookRotation(n, Vector3.up)) * Quaternion.Euler(0f, 0f, s.Tilt);
            go.transform.localScale = new Vector3(DecalSize, DecalSize, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = _quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Stickers125Switch.Set.decal;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (LiteLevel.On) r.sharedMaterial = LiteDecalMat(sp != null ? (Texture)sp.texture : Texture2D.whiteTexture);   // TOWN2 (Lite): a material a picture, not a property block (a block takes the renderer out of the SRP batcher)
            else
            {
                r.GetPropertyBlock(_mpb);
                _mpb.SetTexture(BaseMap, sp != null ? (Texture)sp.texture : Texture2D.whiteTexture);
                _mpb.SetTexture(MainTex, sp != null ? (Texture)sp.texture : Texture2D.whiteTexture);
                _mpb.SetColor(BaseColor, Color.white);
                r.SetPropertyBlock(_mpb);
            }
            // the glint: a small twinkle at the upper right corner, blinking for a moment every few seconds
            var g = new GameObject("Glint");
            g.transform.SetParent(go.transform, false);
            g.transform.localPosition = new Vector3(0.34f, 0.34f, -0.004f);
            g.transform.localScale = Vector3.zero;
            g.AddComponent<MeshFilter>().sharedMesh = _quad;
            var gr = g.AddComponent<MeshRenderer>();
            gr.sharedMaterial = Stickers125Switch.Set.decal;
            gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            gr.receiveShadows = false;
            if (LiteLevel.On) gr.sharedMaterial = LiteDecalMat(_glintTex);
            else
            {
                gr.GetPropertyBlock(_mpb);
                _mpb.SetTexture(BaseMap, _glintTex); _mpb.SetTexture(MainTex, _glintTex); _mpb.SetColor(BaseColor, Color.white);
                gr.SetPropertyBlock(_mpb);
            }
            if (LiteLevel.On) gr.enabled = false;   // TOWN2: an idle glint is a zero-size quad that still costs a draw call; Twinkle switches it on while it shows
            return new Live { S = s, T = go.transform, Glint = g.transform, R = r, GlintR = gr, Phase = (s.N * 1.37f) % 4f };
        }

        // ---------- near a sticker ----------

        float _liteNext; bool _liteNear;   // TOWN3 (Lite): the housekeeping runs 20 times a second; every frame only while she is near a sticker, walking to one, or the book is open, and on an E press
        void Update()
        {
            if (LiteLevel.On)
            {
                float now = Time.unscaledTime; Keyboard kbE = Keyboard.current;
                if (now < _liteNext && !_liteNear && _pending == null && !_bookOpen && !(kbE != null && kbE.eKey.wasPressedThisFrame)) return;
                _liteNext = now + 0.05f; _liteNear = false;
            }
            if (_bookBtn != null && _bound) { PollBook(); PaintBookLabel(); }
            if (_root == null || !TryBind()) return;
            if (TestMode && Time.unscaledTime >= _nextTargets) { _nextTargets = Time.unscaledTime + 0.4f; try { LogTargets(); } catch (System.Exception) { Debug.Log("WT_TARGETS_SKIP stickers125"); } }
            bool litePc = LiteLevel.On && _game != null && _game.Player != null; Vector3 litePos = litePc ? _game.Player.transform.position : Vector3.zero;
            foreach (Live l in _live) if (l.T != null && !l.Popping) { Twinkle(l); if (litePc) LiteFar(l, litePos); }
            if (_lineUntil > 0f && Time.unscaledTime >= _lineUntil) { _lineUntil = 0f; if (_ui != null) _ui.SetPin("stk125_line", "", Vector2.zero, false); }
            if (_game.Player == null || !_game.IsFree || _busy)
            {
                if (TestMode && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) Debug.Log("WT_STICK125_TEST e_blocked free=" + (_game.IsFree ? 1 : 0) + " busy=" + (_busy ? 1 : 0) + " mode=" + HitchProbe.Mode);   // round 7: why an E press took nothing
                if (_ui != null) _ui.SetPin("stk125_near", "", Vector2.zero, false); return;
            }
            Vector3 p = _game.Player.transform.position;
            Live nearest = null; float best = float.MaxValue;
            _rx.Clear(); _rz.Clear(); _rnx.Clear(); _rnz.Clear(); _rl.Clear();
            foreach (Live l in _live)
            {
                if (l.T == null || l.Popping) continue;
                _rx.Add(l.T.position.x); _rz.Add(l.T.position.z); _rnx.Add(l.S.Floor ? 0f : l.S.Nx); _rnz.Add(l.S.Floor ? 0f : l.S.Nz); _rl.Add(l);
            }
            // the rule lives in Stickers125Reach (tested): the nearest decal she is in front of, from where she really stands
            int ni = Stickers125Reach.Nearest(_rx, _rz, _rnx, _rnz, p.x, p.z, float.MaxValue);
            if (ni >= 0) { nearest = _rl[ni]; best = Flat(p, nearest.T.position); if (best <= TalkRange + 3f) _liteNear = true; }
            if (nearest == null) { _ui.SetPin("stk125_near", "", Vector2.zero, false); return; }
            Camera cam = _game.Cam;
            if (cam != null && best <= TalkRange + 0.6f)
            {
                Vector3 sp = cam.WorldToScreenPoint(nearest.T.position + Vector3.up * 0.4f);
                Cam360Keep.Offer("stk125", nearest.T.position + Vector3.up * 0.4f);   // CAM360K: the decal stays on screen while the lens is pulled in
                bool show = best <= TalkRange && sp.z > 0f && sp.x > 100f && sp.x < Screen.width - 100f && sp.y > 60f && sp.y < Screen.height - 110f;
                if (best <= TalkRange && !show && Cam360.Active)   // CAM360J: the follow lens close behind her can leave the decal beside her or under the frame: park the prompt at the nearest safe spot on screen instead of hiding it (E still works)
                { sp = new Vector3(Mathf.Clamp(sp.z > 0f ? sp.x : Screen.width * 0.5f, 110f, Screen.width - 110f), Mathf.Clamp(sp.z > 0f ? sp.y : 70f, 70f, Screen.height - 120f), 1f); show = true; }
                if (best <= TalkRange) WorldInput.OfferE("sticker", best, "take sticker", new Vector2(sp.x, sp.y), false);   // 12.5 part 3: the one E arbiter
                _ui.SetPin("stk125_near", WorldInput.EText("sticker", "sticker!"), sp, show);
            }
            else _ui.SetPin("stk125_near", "", Vector2.zero, false);
            Keyboard kb = Keyboard.current;
            if (best <= TalkRange && kb != null && kb.eKey.wasPressedThisFrame && WorldInput.EWins("sticker")) { Take(nearest); return; }
            if (_pending != null)
            {
                if (_pending.T == null || _pending.Popping) _pending = null;
                else
                {
                    float dp = Flat(p, _pending.T.position);
                    if (dp <= PendingRange) { Live g = _pending; _pending = null; Take(g); return; }
                    if (!_game.Player.HasTarget) { Live g = _pending; _pending = null; if (dp <= PendingRange + 1.4f) Take(g); }
                }
            }
        }

        /// <summary>TOWN2, Lite only: a decal more than 20 m from her is not drawn (back on inside 18 m) (a 0.6 m sticker is a few pixels there and she cannot reach it; its twinkle still shows from any distance). One draw call less each, in the town and the hub.</summary>
        const float LiteFarOff = 20f, LiteFarOn = 18f;
        void LiteFar(Live l, Vector3 pc)
        {
            if (l.R == null) return;
            Vector3 d = l.T.position - pc; d.y = 0f; float dd = d.sqrMagnitude;
            bool far = l.Far ? dd > LiteFarOn * LiteFarOn : dd > LiteFarOff * LiteFarOff;
            if (far != l.Far) { l.Far = far; l.R.enabled = !far; }
        }

        void Twinkle(Live l)
        {
            float t = (Time.unscaledTime + l.Phase) % 4.2f;
            float k = t < 0.7f ? Mathf.Sin(t / 0.7f * Mathf.PI) : 0f;
            if (LiteLevel.On)
            {   // TOWN2: Lite touches and draws the glint only while it twinkles (idle, it was a transform update and a draw call every frame)
                if (k <= 0f) { if (l.GlintOn) { l.GlintOn = false; l.Glint.localScale = new Vector3(0f, 0f, 1f); if (l.GlintR != null) l.GlintR.enabled = false; } return; }
                if (!l.GlintOn) { l.GlintOn = true; if (l.GlintR != null) l.GlintR.enabled = true; }
            }
            float s = 0.26f * k;
            if (l.Glint != null) { l.Glint.localScale = new Vector3(s, s, 1f); l.Glint.localRotation = Quaternion.Euler(0f, 0f, t * 90f); }
        }

        /// <summary>The screen distance from a click to the sticker OnClick would take, or float.MaxValue when it would take none (the "sticker" click probe in WorldInput).</summary>
        float ClickDistance(Vector2 screen)
        {
            if (_root == null || _game == null || !_game.IsFree || _game.Cam == null || _game.Player == null || _busy) return float.MaxValue;
            float best = float.MaxValue, reach = Screen.height * 0.055f;
            foreach (Live l in _live)
            {
                if (l.T == null || l.Popping) continue;
                Vector3 s0 = _game.Cam.WorldToScreenPoint(l.T.position);
                if (s0.z <= 0f) continue;
                float d = Vector2.Distance(screen, s0);
                if (d < reach && d < best) best = d;
            }
            return best;
        }

        bool OnClick(Vector2 screen)
        {
            if (_root == null || _game == null || !_game.IsFree || _game.Cam == null || _game.Player == null || _busy) return false;
            Camera cam = _game.Cam;
            Live hit = null; float best = Screen.height * 0.055f;
            foreach (Live l in _live)
            {
                if (l.T == null || l.Popping) continue;
                Vector3 s0 = cam.WorldToScreenPoint(l.T.position);
                if (s0.z <= 0f) continue;
                float d = Vector2.Distance(screen, s0);
                if (d < best) { best = d; hit = l; }
            }
            if (hit == null) return false;
            if (_game.CrewClickDistance(screen) < best) return false;   // 12.5 part 2: a crew member nearer the click is theirs (records sticker 2 beside crew 3)
            if (Flat(_game.Player.transform.position, hit.T.position) <= PendingRange) { Take(hit); return true; }
            _pending = hit;
            _game.Player.WalkTo(new Vector3(hit.S.Sx, 0f, hit.S.Sz));
            return true;
        }

        // ---------- taking one ----------

        void Take(Live l)
        {
            if (l == null || l.T == null || l.Popping || Data == null || Boot.Store == null) return;
            _pending = null;
            string gift;
            S125Found r = Stickers125Save.Take(Boot.Store.Blob, State, Data, AreaNow, l.S.N, out gift);
            if (!r.New) return;
            _game.FlushWorld();   // the same flush the world game uses: the world state and the save, now
            Vector3 pp = _game.Player != null ? _game.Player.transform.position : Vector3.zero;
            Debug.Log("WT_STICK125 found area=" + AreaNow + " n=" + l.S.N + " design=" + l.S.Design + " count=" + r.InArea + " coins=" + r.Coins + " total=" + State.Total + " player=" + F(pp.x) + ":" + F(pp.z) + " d=" + F(Flat(pp, l.T.position)));
            if (r.Coins > 0) CoinChip.Notify(r.Coins);
            string line = "sticker " + r.InArea + " of " + Data.Area(AreaNow).Stickers.Count + "!  +" + r.Coins + " coins";
            if (r.AreaComplete) { int cnt = Data.Area(AreaNow).Stickers.Count; line = cnt >= Stickers125Data.PerArea ? "all ten here!" : "all " + cnt + " here!"; if (gift.Length > 0) { line += "  " + GiftLine(gift) + " is in your box"; Debug.Log("WT_STICK125 gift area=" + AreaNow + " id=" + gift); } }
            Sfx.Play(r.AreaComplete ? SfxId.StrumBig : SfxId.Pop);
            StartCoroutine(PopRoutine(l, line, r.AreaComplete ? 5f : 3f));
        }

        string GiftLine(string id)
        {
            S125Area a = Data.Area(AreaNow);
            return a != null && a.GiftName.Length > 0 ? "the " + a.GiftName : "a gift";
        }

        IEnumerator PopRoutine(Live l, string line, float seconds)
        {
            l.Popping = true;
            Vector3 world = l.T.position;
            if (l.Glint != null) l.Glint.gameObject.SetActive(false);
            _lineUntil = Time.unscaledTime + seconds;
            float t = 0f;
            Vector3 baseScale = l.T.localScale;
            // eight twinkles fly out from the decal
            var bits = new List<Transform>(); var dirs = new List<Vector3>();
            for (int i = 0; i < 8; i++)
            {
                var b = new GameObject("Bit"); b.transform.SetParent(_root, false);
                b.transform.position = world + l.T.forward * 0.05f;
                b.transform.rotation = l.T.rotation;
                b.AddComponent<MeshFilter>().sharedMesh = _quad;
                var br = b.AddComponent<MeshRenderer>(); br.sharedMaterial = Stickers125Switch.Set.decal; br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; br.receiveShadows = false;
                br.GetPropertyBlock(_mpb); _mpb.SetTexture(BaseMap, _glintTex); _mpb.SetTexture(MainTex, _glintTex); _mpb.SetColor(BaseColor, Color.white); br.SetPropertyBlock(_mpb);
                b.transform.localScale = Vector3.one * 0.2f;
                bits.Add(b.transform);
                float a = i * Mathf.PI * 0.25f;
                dirs.Add(l.T.right * Mathf.Cos(a) + l.T.up * Mathf.Sin(a) + l.T.forward * 0.4f);
            }
            while (t < 0.55f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.55f);
                float sc = k < 0.35f ? Mathf.Lerp(1f, 1.35f, k / 0.35f) : Mathf.Lerp(1.35f, 0f, (k - 0.35f) / 0.65f);
                if (l.T != null) l.T.localScale = baseScale * sc;
                for (int i = 0; i < bits.Count; i++) if (bits[i] != null) { bits[i].position = world + dirs[i] * (0.15f + k * 0.8f); bits[i].localScale = Vector3.one * 0.2f * (1f - k); }
                if (_game != null && _game.Cam != null && _ui != null) _ui.SetPin("stk125_line", line, _game.Cam.WorldToScreenPoint(world + Vector3.up * 0.5f), true);
                yield return null;
            }
            foreach (Transform b in bits) if (b != null) Destroy(b.gameObject);
            if (l.T != null) Destroy(l.T.gameObject);
            _live.Remove(l);
            // keep the line up until its time, riding where the sticker was
            while (_lineUntil > 0f && Time.unscaledTime < _lineUntil)
            {
                if (_game != null && _game.Cam != null && _ui != null) _ui.SetPin("stk125_line", line, _game.Cam.WorldToScreenPoint(world + Vector3.up * 0.5f), _game.Cam.WorldToScreenPoint(world).z > 0f);
                yield return null;
            }
        }

        // ---------- tests ----------

        void LogTargets()
        {
            Camera cam = _game != null ? _game.Cam : null;
            if (cam == null) return;
            var sb = new StringBuilder("WT_STICK125_TARGETS area=" + AreaNow);
            foreach (Live l in _live)
            {
                if (l.T == null || l.Popping) continue;
                Vector3 s = cam.WorldToScreenPoint(l.T.position);
                sb.Append(' ').Append(l.S.N).Append('=').Append(Mathf.RoundToInt(s.x).ToString(CultureInfo.InvariantCulture)).Append(':')
                  .Append(Mathf.RoundToInt(Screen.height - s.y).ToString(CultureInfo.InvariantCulture)).Append(':').Append(s.z > 0f ? "on" : "off");
            }
            Debug.Log(sb.ToString());
        }

        /// <summary>SendMessage entry (GameObject "Stickers125"); the same commands as the WorldGame bridge.</summary>
        public void TestStick125(string cmd) { TestCommand(cmd); }

        bool TestCommand(string cmd)
        {
            if (!TestMode || _game == null || Data == null) return false;
            if (cmd == "where") { LogWhere(); return true; }
            if (cmd == "reset")
            {
                if (Boot.Store == null) return false;
                Stickers125Save.Reset(Boot.Store.Blob, State);
                _game.FlushWorld();
                Apply(SceneManager.GetActiveScene());
                Debug.Log("WT_STICK125_TEST reset");
                return true;
            }
            if (cmd == "book") return OpenBook(-1);
            if (cmd.StartsWith("bookpage:", StringComparison.Ordinal)) { int pg; if (_bookOpen && int.TryParse(cmd.Substring(9), NumberStyles.Integer, CultureInfo.InvariantCulture, out pg)) { JournalScreen js = _ui.Stack.Top as JournalScreen; if (js != null) { js.GoTo(pg); Debug.Log("WT_STICK125_TEST bookpage=" + pg + " now=" + js.PageNumber + " of " + js.PageCount); return true; } } return false; }
            if (cmd == "bookclose") { if (_bookOpen) { _ui.Stack.Pop(); return true; } return false; }
            if (cmd == "vis") { if (!_busy) StartCoroutine(VisRoutine()); return true; }
            if (cmd.StartsWith("stand:", StringComparison.Ordinal))
            {
                int n; S125Area a = Data.Area(AreaNow);
                if (a == null || !int.TryParse(cmd.Substring(6), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || a.ByN(n) == null || _game.Player == null) return false;
                S125Sticker s = a.ByN(n);
                _game.Player.StopWalking(); _game.Player.Place(new Vector3(s.Wx, 0f, s.Wz));
                Debug.Log("WT_STICK125_TEST stand n=" + n + " at=" + F(s.Wx) + ":" + F(s.Wz));
                return true;
            }
            if (cmd.StartsWith("find:", StringComparison.Ordinal))
            {
                string[] p = cmd.Split(':');
                int n;
                S125Area a = p.Length == 3 ? Data.Area(p[1]) : null;
                S125Sticker s = a != null && int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? a.ByN(n) : null;
                if (s == null || p[1] != AreaNow || _game.Player == null || !_game.IsFree) { Debug.Log("WT_STICK125_TEST find=" + cmd + " missing=1 here=" + AreaNow + " free=" + (_game.IsFree ? 1 : 0)); return false; }
                if (State.Has(AreaNow, s.N)) { Debug.Log("WT_STICK125_TEST find=" + cmd + " already=1"); return false; }
                // beside it: on her stand point, so E (or a click) takes it
                _pending = null;
                _game.Player.StopWalking();
                _game.Player.Place(new Vector3(s.Sx, 0f, s.Sz));
                Debug.Log("WT_STICK125_TEST find area=" + AreaNow + " n=" + s.N + " player=" + F(s.Sx) + ":" + F(s.Sz) + " d=" + F(Flat(new Vector3(s.Sx, 0f, s.Sz), new Vector3(s.X, 0f, s.Z))));
                return true;
            }
            return false;
        }

        void LogWhere()
        {
            var sb = new StringBuilder("WT_STICK125_WHERE area=" + AreaNow);
            S125Area a = Data.Area(AreaNow);
            if (a != null) { sb.Append(" total=").Append(a.Stickers.Count).Append(" found=").Append(State.Count(AreaNow)).Append(" hiding=").Append(_live.Count); }
            foreach (Live l in _live) if (l.T != null) sb.Append(' ').Append(l.S.N).Append('=').Append(F(l.T.position.x)).Append(':').Append(F(l.T.position.z));
            Vector3 p = _game.Player != null ? _game.Player.transform.position : Vector3.zero;
            sb.Append(" player=").Append(F(p.x)).Append(':').Append(F(p.z));
            sb.Append(" all=").Append(State.Total).Append(" gifts=").Append(State.Gifts.Count);
            sb.Append(" coins=").Append(Boot.Store != null ? Boot.Store.Blob.Fans.Coins : -1);
            sb.Append(" mask=").Append(a != null ? FoundMask(AreaNow) : 0);
            Debug.Log(sb.ToString());
        }

        static int FoundMask(string area) { int m; return State.Found.TryGetValue(area, out m) ? m : 0; }

        /// <summary>
        /// The visibility rule of the gremlin battles, for stickers: for each sticker of this area (found or not), she stands at its nearest walk-line point (its data "wx,wz"), the camera settles, and 5 points of its quad
        /// (centre and the four corners pulled in a fifth) must be in front of the lens and on screen, the wall must face the lens, and it must be near enough to read. That a solid does not stand between the lens
        /// and the quad is measured in the Editor against the real meshes when the data is made (<c>vis</c> in the data, tested by Stickers125VisTests): the places' walls are merged meshes with no physics in the
        /// web build. Logs <c>WT_STICK125_VIS area= n= on=k/5 face= d= offline= ok=</c> per sticker and <c>WT_STICK125_VIS_DONE</c>.
        /// </summary>
        IEnumerator VisRoutine()
        {
            S125Area a = Data.Area(AreaNow);
            if (a == null || _game.Player == null || _game.Cam == null) { Debug.Log("WT_STICK125_VIS_DONE area=" + AreaNow + " n=0 ok=0 pct=0"); yield break; }
            _busy = true;
            Vector3 back = _game.Player.transform.position;
            int ok = 0, n = 0;
            foreach (S125Sticker s in a.Stickers)
            {
                _game.Player.StopWalking();
                _game.Player.Place(new Vector3(s.Wx, 0f, s.Wz));
                // CAM360K: with the follow camera she has walked up to the sticker, so she FACES it and the lens has swung round behind her (the old fixed view did not care which way she faced); the lens needs its swing time
                Vector3 toDecal = new Vector3(s.X - s.Wx, 0f, s.Z - s.Wz);
                if (Cam360.Active && toDecal.sqrMagnitude > 0.01f) _game.Player.transform.rotation = Quaternion.LookRotation(toDecal.normalized, Vector3.up);
                float t = 0f, settle = Cam360.Active ? 3.4f : 1.7f;
                while (t < settle) { t += Time.unscaledDeltaTime; Cam360Keep.Offer("stk125", new Vector3(s.X, s.Y, s.Z)); yield return null; }   // the offer the hunt makes when she is by a sticker (the hunt's Update is busy during this routine)
                Camera cam = _game.Cam;
                Vector3 c = new Vector3(s.X, s.Y, s.Z);
                Vector3 nrm = s.Floor ? Vector3.up : new Vector3(s.Nx, 0f, s.Nz);
                Vector3 right = s.Floor ? Vector3.right : Vector3.Cross(Vector3.up, nrm).normalized, upv = s.Floor ? Vector3.forward : Vector3.up;
                float h = DecalSize * 0.5f * 0.8f;
                Vector3[] pts = { c, c + right * h + upv * h, c - right * h + upv * h, c + right * h - upv * h, c - right * h - upv * h };
                int on = 0;
                foreach (Vector3 q in pts)
                {
                    Vector3 v = cam.WorldToViewportPoint(q);
                    if (v.z > 0.5f && v.x > 0.03f && v.x < 0.97f && v.y > 0.05f && v.y < 0.95f) on++;
                }
                bool face = Vector3.Dot((cam.transform.position - c).normalized, nrm) > 0.2f;
                float d = Vector3.Distance(cam.transform.position, c);
                bool good = on == 5 && face && d < 22f && s.Vis >= 0.999f;
                n++; if (good) ok++;
                Debug.Log("WT_STICK125_VIS area=" + AreaNow + " n=" + s.N + " on=" + on + "/5 face=" + (face ? 1 : 0) + " d=" + F(d) + " offline=" + s.Vis.ToString("0.00", CultureInfo.InvariantCulture) + " ok=" + (good ? 1 : 0));
            }
            _game.Player.StopWalking(); _game.Player.Place(back);
            Debug.Log("WT_STICK125_VIS_DONE area=" + AreaNow + " n=" + n + " ok=" + ok + " pct=" + (n == 0 ? 0 : Mathf.RoundToInt(100f * ok / n)));
            _busy = false;
        }
    }
}
