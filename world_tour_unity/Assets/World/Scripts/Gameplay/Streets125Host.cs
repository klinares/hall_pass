using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using WorldTour.Core.Tour;
using WorldTour.Game.Audio;
using WorldTour.Game.Ui;
using System.Collections.Generic;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Phase 12.5 (STREETA): the run-time part of the extra venue streets. A persistent object (made after the first scene, only in the 3D world and only when the build holds a Street125_ scene,
    /// so with the build switch off nothing here ever runs) that reads <c>streets125.json</c> (<see cref="Streets125"/>) and, on every scene load:
    /// in a venue it makes the gate to that venue's street (a ring, an arrow and a signpost with the street's name, cloned from the scene's own exit ring so they match the look, tinted green);
    /// in a street (its WorldPlace interior starts with street125_) it makes the gate back, at the data's <c>leave</c> spot.
    /// Walking into the ring (armed only when she did not arrive beside it), pressing E within 2.4 m or clicking the sign or ring takes her through with the same fade as a shop door
    /// (<see cref="WorldGame.GoThroughDoor"/>). Going in, the save holds the data's <c>back</c> spot in the venue, so coming out (or a reload inside) puts her there.
    /// Logs: WT_STREET125 data / gate / enter venue=&lt;v&gt; / exit venue=&lt;v&gt;, and in test mode WT_STREET125_TARGETS (the gate's screen position for the web tests).
    /// Test hook: WorldGame.TestStreet125 -> <see cref="Test"/> ("in", "out", "where").
    /// </summary>
    public sealed class Streets125Host : MonoBehaviour
    {
        public const string ObjectName = "Streets125Host", GateName = "Gate125", KitName = "Gate125Kit";
        public const float AutoRange = 1.3f, TalkRange = 2.4f;
        static readonly Color GateGreen = new Color(0.22f, 0.78f, 0.55f);

        public static Streets125Host Instance { get; private set; }
        public static Streets125 Data { get; private set; }

        enum Where { None, Venue, Street }

        WorldGame _game;
        WorldUi _ui;
        bool _bound, _dataTried, _setupRunning;
        Where _where = Where.None;
        Transform _kit;
        string _venue = "", _label = "", _target = "";
        Vector3 _gate, _back;
        Transform _root, _sign;
        bool _armed, _going, _pending;
        float _nextTargets;
        readonly List<Street125Spot> _spotList = new List<Street125Spot>();
        Street125Spot _spotPending;
        Vector3 _arrive;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; Data = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null || Application.isEditor) return;
            if (UnityEngine.Object.FindFirstObjectByType<WorldTour.World.PlayerController>() == null) return;   // only the 3D world
            if (!Streets125.AnyInBuild()) return;   // the switch is off: nothing runs
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            go.AddComponent<Streets125Host>();
        }

        void Awake() { Instance = this; }
        void OnEnable() { SceneManager.sceneLoaded += OnLoaded; }
        void OnDisable() { SceneManager.sceneLoaded -= OnLoaded; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        static bool TestMode { get { return WorldGame.TestMode; } }
        static string F(float v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }
        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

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
            string url = Application.streamingAssetsPath.TrimEnd('/') + "/" + Streets125.DataFile;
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

        /// <summary>Reads the data text (null or bad = no gates and a log line).</summary>
        public static void SetData(string text)
        {
            Data = Streets125.Parse(text);
            foreach (string p in Data.Problems) Debug.LogWarning("[streets125] " + p);
            Debug.Log("WT_STREET125 data streets=" + Data.Streets.Count + " problems=" + Data.Problems.Count);
        }

        void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            Forget();
            if (!_setupRunning) StartCoroutine(SetupWhenReady(scene));
        }

        void Forget()
        {
            if (_ui != null) _ui.SetPin("street125", "", Vector2.zero, false);
            HideLabels();
            _root = null; _sign = null; _where = Where.None; _venue = ""; _target = ""; _going = false; _pending = false;
            _spotList.Clear(); _spotPending = null;
            if (_ui != null) _ui.SetPin("street125_spot", "", Vector2.zero, false);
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

        bool TryBind()
        {
            if (_bound) return true;
            if (WorldGame.Instance == null) return false;
            _ui = UnityEngine.Object.FindFirstObjectByType<WorldUi>();
            if (_ui == null || _ui.Stack == null) return false;
            _game = WorldGame.Instance;
            _bound = true;
            var prev = WorldTour.World.WorldInput.ClickUsed;
            WorldTour.World.WorldInput.ClickUsed = p => OnClick(p) || (prev != null && prev(p));
            return true;
        }

        // ---------- the gate ----------

        void Apply(Scene scene)
        {
            if (!TryBind()) return;
            string interior = WorldPlace.InteriorOf();
            string place = _game.PlaceId;
            Street125Entry e = null; Street125Pose at = null;
            if (Streets125.IsInterior(interior))
            {
                _venue = Streets125.VenueOfInterior(interior);
                e = Data.Find(_venue);
                if (e == null) return;
                _where = Where.Street; at = e.leave;
                if (e.spots != null) _spotList.AddRange(e.spots);
                _target = WorldPlace.SceneName(_venue);
            }
            else if (interior.Length == 0 && !HubRules.IsHub(place) && !_game.InInterior)
            {
                e = Data.Find(place);
                string scn = Streets125.SceneOf(Data, place);
                if (e == null || scn == null) return;
                _venue = place; _where = Where.Venue; at = e.gate; _target = scn;
                _back = e.back.Position;
            }
            if (e == null || at == null) return;
            _label = e.label;
            _arrive = e.arrive.Position;
            _gate = at.Position;
            _root = BuildGate(scene, at.yaw, _where == Where.Venue ? e.label : "back");
            if (_where == Where.Street) StreetClose36.Apply(scene, _venue);
            Vector3 p = _game.Player.transform.position;
            _armed = Flat(p, _gate) > AutoRange + 0.6f;
            Debug.Log("WT_STREET125 gate venue=" + _venue + " side=" + (_where == Where.Venue ? "venue" : "street") + " x=" + F(_gate.x) + " z=" + F(_gate.z) + " built=" + (_root != null ? 1 : 0));
        }

        /// <summary>The gate made from the scene's own exit ring (a venue's ExitSpot, or the street's hidden Gate125Kit): ring, hole, arrow, and a signpost with the name on it.</summary>
        Transform BuildGate(Scene scene, float yaw, string text)
        {
            Transform tpl = FindTemplate(scene);
            if (tpl != null && _kit == null && _where == Where.Venue) { _kit = Instantiate(tpl, transform); _kit.name = KitName + "Copy"; _kit.gameObject.SetActive(false); }   // kept for a street scene that has no ring of its own
            if (tpl == null) tpl = _kit;
            var root = new GameObject(GateName).transform;
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            root.position = _gate;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (tpl == null) { Debug.LogWarning("[streets125] no exit ring to copy in " + scene.name + ": the gate has no picture"); return root; }
            foreach (string n in new[] { "Ring", "RingHole" })
            {
                Transform src = tpl.Find(n);
                if (src == null) continue;
                Transform c = Instantiate(src, root);
                c.name = n; c.localPosition = src.localPosition; c.localRotation = src.localRotation; c.localScale = src.localScale;
                Tint(c.gameObject);
            }
            Transform arrow = tpl.Find("Arrow");
            if (arrow != null)
            {
                Transform c = Instantiate(arrow, root);
                c.name = "Arrow"; c.localPosition = arrow.localPosition; c.localRotation = Quaternion.Euler(0f, -90f, 0f); c.localScale = arrow.localScale;   // the shaft points along +X: turn it to the gate's forward
            }
            Transform sign = tpl.Find("TourMapSign");
            if (sign != null)
            {
                var holder = new GameObject("Signpost").transform;
                SceneManager.MoveGameObjectToScene(holder.gameObject, scene);
                holder.SetParent(root, false);
                holder.rotation = Quaternion.identity;   // the board faces the play camera (south), whatever way the arrow points
                Vector3 side = (_where == Where.Venue ? _back : _arrive) - _gate; side.y = 0f; side = side.sqrMagnitude > 0.01f ? side.normalized : Vector3.right;
                holder.position = _where == Where.Venue ? _gate + side * 1.9f : _gate + new Vector3(3.6f, 0f, 0f);   // in the street the board stands beside the lane: she arrives with the camera behind her, so a board in front would hide the view
                foreach (string n in new[] { "Pole", "Board" })
                {
                    Transform src = sign.Find(n);
                    if (src == null) continue;
                    Transform c = Instantiate(src, holder);
                    c.name = n; c.localPosition = src.localPosition; c.localRotation = src.localRotation; c.localScale = src.localScale;
                    if (n == "Board") { c.localScale = new Vector3(2.0f, 0.6f, src.localScale.z); c.localPosition = new Vector3(0f, 2.55f, 0f); Tint(c.gameObject); AddText(c, text); }
                }
                _sign = holder;
                var near = new System.Collections.Generic.List<Renderer>(holder.GetComponentsInChildren<Renderer>(true));
                TextMeshPro label;
                if (_labels.TryGetValue(text, out label) && label != null && label.GetComponent<Renderer>() != null) { label.GetComponent<Renderer>().forceRenderingOff = false; near.Add(label.GetComponent<Renderer>()); }
                WorldTour.World.MouseLook.NearLens = near.ToArray();
            }
            return root;
        }

        static Transform FindTemplate(Scene scene)
        {
            foreach (GameObject r in scene.GetRootGameObjects())
            {
                if (r.name == "ExitSpot" || r.name == KitName) return r.transform;
                Transform t = r.transform.Find("ExitSpot");
                if (t != null) return t;
            }
            return null;
        }

        static void Tint(GameObject go)
        {
            var pb = new MaterialPropertyBlock();
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.GetPropertyBlock(pb);
                pb.SetColor("_BaseColor", GateGreen);
                pb.SetColor("_EmissionColor", GateGreen * 0.9f);
                r.SetPropertyBlock(pb);
                r.gameObject.SetActive(true);
            }
        }

        // 12.5 part 2: one TextMeshPro per label text, made the first time and reused on every later visit (it hangs on this host, which lives across scenes; a label made per visit and
        // destroyed with its scene left the GL buffer count rising in world_memory). Placed in world space on the board each time and hidden when the scene changes.
        readonly Dictionary<string, TextMeshPro> _labels = new Dictionary<string, TextMeshPro>();

        void HideLabels() { foreach (TextMeshPro t in _labels.Values) if (t != null) t.gameObject.SetActive(false); }

        void AddText(Transform board, string text)
        {
            TextMeshPro tmp;
            if (!_labels.TryGetValue(text, out tmp) || tmp == null)
            {
                var go = new GameObject("Text_Gate125");
                go.transform.SetParent(transform, false);
                tmp = go.AddComponent<TextMeshPro>();
                TMP_FontAsset font = Theme.Font(FontRole.Display);
                if (font != null) tmp.font = font;
                tmp.text = text;
                tmp.fontSize = 3.6f;
                tmp.enableAutoSizing = true; tmp.fontSizeMin = 1.5f; tmp.fontSizeMax = 4.2f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Color.white;
                tmp.rectTransform.sizeDelta = new Vector2(1.9f, 0.55f);
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                _labels[text] = tmp;
            }
            Transform t = tmp.transform;
            Vector3 ls = board.localScale, lo = board.lossyScale;
            t.position = board.TransformPoint(new Vector3(0f, 0f, -0.62f));
            t.rotation = board.rotation;
            t.localScale = new Vector3(lo.x / ls.x, lo.y / ls.y, lo.z / ls.z);
            tmp.gameObject.SetActive(true);
        }

        // ---------- near the gate ----------

        void Update()
        {
            if (_where == Where.None || _root == null || !TryBind()) return;
            if (TestMode && Time.unscaledTime >= _nextTargets) { _nextTargets = Time.unscaledTime + 0.4f; try { LogTargets(); } catch (System.Exception) { Debug.Log("WT_TARGETS_SKIP streets125"); } }
            if (_going || !_game.IsFree || _game.Player == null) { HidePin(); return; }
            Vector3 p = _game.Player.transform.position;
            float d = Flat(p, _gate);
            ShowPin(d);
            Keyboard kb = Keyboard.current;
            bool e = kb != null && kb.eKey.wasPressedThisFrame;
            if (d <= TalkRange)
            {
                Camera c0 = _game.Cam;
                Vector3 a0 = c0 != null ? c0.WorldToScreenPoint(_gate + Vector3.up * 3.2f) : Vector3.zero;
                WorldInput.OfferE("gate", d, _where == Where.Venue ? "go to " + _label : "go back", new Vector2(a0.x, a0.y), false);   // 12.5 part 3: the one E arbiter
            }
            if (UpdateSpots(p, e)) return;
            if (!_armed && d > AutoRange + 1.2f) _armed = true;
            if (d <= TalkRange && e && WorldInput.EWins("gate")) { Go(); return; }
            if (_armed && d <= AutoRange) { Go(); return; }
            if (_pending && !_game.Player.HasTarget) { _pending = false; if (d <= TalkRange + 1.0f) Go(); }
        }

        void HidePin() { if (_ui != null) { _ui.SetPin("street125", "", Vector2.zero, false); _ui.SetPin("street125_spot", "", Vector2.zero, false); } }

        // ---------- the small things to do: a notice board, a photo spot ----------

        /// <summary>The pin over the nearest spot, E beside it, a click on it. True when a card was opened this frame.</summary>
        bool UpdateSpots(Vector3 p, bool e)
        {
            Street125Spot near = null; float best = float.MaxValue;
            foreach (Street125Spot s in _spotList) { if (!Streets125.Offered(s, Season12.Active)) continue; float d = Flat(p, s.Position); if (d < best) { best = d; near = s; } }   // FIX3
            Camera cam = _game.Cam;
            if (near == null || cam == null || best > 7f) { _ui.SetPin("street125_spot", "", Vector2.zero, false); _spotPending = null; return false; }
            Vector3 sp = cam.WorldToScreenPoint(near.Position + Vector3.up * 2.9f);
            Cam37Keep.OfferBody("street125_spot", near.Position + Vector3.up * 0.3f, near.Position + Vector3.up * 2.9f);   // CAM37
            bool show = sp.z > 0f && sp.x > 120f && sp.x < Screen.width - 120f && sp.y > 60f && sp.y < Screen.height - 110f;
            if (best <= TalkRange) WorldInput.OfferE("spot", best, near.kind == "photo" ? "take photo" : "read notice", new Vector2(sp.x, sp.y), false);   // 12.5 part 3: the one E arbiter
            _ui.SetPin("street125_spot", best <= TalkRange ? WorldInput.EText("spot", near.title) : near.title, sp, show);
            if (best <= TalkRange && e && WorldInput.EWins("spot")) { OpenSpot(near); return true; }
            if (_spotPending != null)
            {
                float dp = Flat(p, _spotPending.Position);
                if (dp <= TalkRange - 0.2f) { Street125Spot s = _spotPending; _spotPending = null; OpenSpot(s); return true; }
                if (!_game.Player.HasTarget) { Street125Spot s = _spotPending; _spotPending = null; if (dp <= TalkRange + 1f) { OpenSpot(s); return true; } }
            }
            return false;
        }

        bool ClickSpot(Vector2 screen)
        {
            Camera cam = _game.Cam;
            Street125Spot hit = null; float best = Screen.height * 0.07f;
            foreach (Street125Spot s in _spotList)
                foreach (float h in Streets125.Offered(s, Season12.Active) ? new[] { 0.3f, 1.2f, 2.2f } : new float[0])   // FIX3
                {
                    Vector3 sc = cam.WorldToScreenPoint(s.Position + Vector3.up * h);
                    if (sc.z <= 0f) continue;
                    float d = Vector2.Distance(screen, sc);
                    if (d < best) { best = d; hit = s; }
                }
            if (hit == null) return false;
            Vector3 p = _game.Player.transform.position;
            if (Flat(p, hit.Position) <= TalkRange - 0.2f) { OpenSpot(hit); return true; }
            _spotPending = hit;
            Vector3 from = p, to = hit.Position; Vector3 dir = from - to; dir.y = 0f; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.back;
            _game.Player.WalkTo(to + dir * 1.7f);
            return true;
        }

        void OpenSpot(Street125Spot s)
        {
            if (_game == null || !_game.IsFree) return;
            _game.BeginCard();
            Debug.Log("WT_STREET125 spot kind=" + s.kind + " venue=" + _venue);
            var buttons = new List<DialogButton>();
            if (s.kind == "photo")
                buttons.Add(new DialogButton
                {
                    Label = "snap!", Closes = false,
                    OnClick = () =>
                    {
                        Sfx.Play(SfxId.Pop);
                        Debug.Log("WT_STREET125 photo venue=" + _venue);
                        _ui.OpenDialog(s.title, "great picture of you and Bellatrix!", null, new List<DialogButton> { new DialogButton { Label = "ok", OnClick = _game.EndCard } }, null);
                    }
                });
            else buttons.Add(new DialogButton { Label = "ok", OnClick = _game.EndCard });
            buttons.Add(new DialogButton { Label = "not now", Ghost = true, OnClick = _game.EndCard });
            _ui.OpenDialog(s.title, s.line, null, buttons, null);
        }

        void ShowPin(float d)
        {
            Camera cam = _game.Cam;
            if (cam == null || d > 10f) { HidePin(); return; }
            Vector3 sp = cam.WorldToScreenPoint(_gate + Vector3.up * 3.2f);
            Cam37Keep.OfferBody("street125_gate", _gate + Vector3.up * 0.3f, _gate + Vector3.up * 3.2f);   // CAM37
            bool show = sp.z > 0f && sp.x > 120f && sp.x < Screen.width - 120f && sp.y > 60f && sp.y < Screen.height - 110f;
            string name = _where == Where.Venue ? _label : "back";
            _ui.SetPin("street125", d <= TalkRange ? WorldInput.EText("gate", name) : name, sp, show);
        }

        bool OnClick(Vector2 screen)
        {
            if (_where == Where.None || _root == null || _going || _game == null || !_game.IsFree || _game.Cam == null) return false;
            Camera cam = _game.Cam;
            float best = Screen.height * 0.07f, near = float.MaxValue; bool hit = false;
            foreach (Vector3 w in new[] { _gate + Vector3.up * 0.1f, _gate + Vector3.up * 1.6f, _sign != null ? _sign.position + Vector3.up * 2.5f : _gate + Vector3.up * 2.5f })
            {
                Vector3 s = cam.WorldToScreenPoint(w);
                if (s.z <= 0f) continue;
                if (Vector2.Distance(screen, s) < best) { hit = true; near = Mathf.Min(near, Vector2.Distance(screen, s)); }
            }
            if (!hit) return ClickSpot(screen);
            if (WorldInput.PersonNearer(screen, near)) return false;   // BUILD39: someone walking past the gate
            Vector3 p = _game.Player.transform.position;
            if (Flat(p, _gate) <= TalkRange - 0.2f) { Go(); return true; }
            _pending = true;
            _game.Player.WalkTo(_gate);
            return true;
        }

        void Go()
        {
            if (_going || _game == null || !_game.IsFree) return;
            _going = true; _pending = false;
            HidePin();
            if (_where == Where.Venue)
            {
                Debug.Log("WT_STREET125 enter venue=" + _venue);
                _game.GoThroughDoor(_target, _back);
            }
            else
            {
                Debug.Log("WT_STREET125 exit venue=" + _venue);
                _game.GoThroughDoor(_target, null);
            }
        }

        void LogTargets()
        {
            if (_game == null || _game.Cam == null || _game.Player == null) return;
            Vector3 a = _game.Cam.WorldToScreenPoint(_gate + Vector3.up * 0.3f);
            Debug.Log("WT_STREET125_TARGETS gate=" + Mathf.RoundToInt(a.x).ToString(CultureInfo.InvariantCulture) + ":" + Mathf.RoundToInt(Screen.height - a.y).ToString(CultureInfo.InvariantCulture)
                + ";d=" + F(Flat(_game.Player.transform.position, _gate)) + ";side=" + (_where == Where.Venue ? "venue" : "street") + ";venue=" + _venue);
        }

        // ---------- the test hook ----------

        /// <summary>Test hook (only with ?wt_test): "in" or "out" goes through this scene's gate, "where" logs the state.</summary>
        public static void Test(string cmd)
        {
            Streets125Host h = Instance;
            if (h == null) { Debug.Log("WT_STREET125 where host=none"); return; }
            if (cmd == "where" || h._where == Where.None)
            {
                Debug.Log("WT_STREET125 where side=" + h._where + " venue=" + h._venue + " gate=" + F(h._gate.x) + ":" + F(h._gate.z) + " data=" + (Data != null ? Data.Streets.Count : -1));
                return;
            }
            if ((cmd == "in" && h._where == Where.Venue) || (cmd == "out" && h._where == Where.Street)) h.Go();
        }
    }
}
