using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using WorldTour.Core.Data;
using WorldTour.Core.Maths;
using WorldTour.Core.Meta;
using WorldTour.Core.Shows;
using WorldTour.Game;
using WorldTour.Game.Audio;
using WorldTour.Game.Data;
using WorldTour.Game.Flow;
using WorldTour.Game.Modes;
using WorldTour.Game.Show;
using WorldTour.Game.Ui;
using WorldTour.World.Gameplay;
using WorldTour.World.Graphics;
using WorldTour.World.Gremlins;
using Live = WorldTour.World.Gremlins13.Gremlins13Hunt.Live;

namespace WorldTour.World.Gremlins13
{
    /// <summary>
    /// Stage 13 (BATTLE13): one jam battle, with an everyday gremlin (3, 4 or 5 right answers by size) or a venue boss (8 to 10 hitting answers in two or three phases). The question panel opens on the
    /// right as for a gig (the same adaptive decks and levels, and the same subject mix as shows: math, words, science, social studies) and the gremlin bounces on the left. Each right answer is a power
    /// chord (first try hits hardest, a hinted or late one still hits); a wrong try or a shown answer costs nothing, the gremlin gets cheeky and "takes a sparkle" that she is told is back when she wins
    /// (a count only: her coins are never touched). Bellatrix's bark, once per battle (button at the bottom left, or F2), stuns the gremlin and shows a free hint. She can walk away at any time (Escape or the
    /// close button): nothing is lost and the gremlin keeps what it had left. A boss hides behind an amp between its phases; the next right answer only finds it. A plain class driven by
    /// <see cref="Gremlins13Hunt"/>. Log lines: WT_GREM13 battle start / q / hit / bark / boss phase / battle end.
    /// </summary>
    public sealed class Gremlins13Battle
    {
        public const string BarkLabel = "bark (F2)";
        /// <summary>ART-B: the button text: the key hint " (F2)" is dropped on a touch device ("bark" stays). Desktop is BarkLabel exactly.</summary>
        public static string BarkText { get { return WorldTour.Game.Ui.TouchWords.StripKeyHint(BarkLabel, TouchMode.On); } }
        /// <summary>ART-H switch (review item 15): on desktop too the dog's bubble stays above the bark button. false = as before.</summary>
        public static bool BubbleClearOfBarkOnDesktop = true;
        const float BarkTop = 131f, BarkClear = 12f;   // ART-B: the bark button spans y 69..131 from the bottom; a bubble stays 12 above it on touch
        /// <summary>Where she may stand, as a direction from the gremlin (x to the right of the screen, z away from the lens), best first.</summary>
        static readonly Vector2[] ClearSides = { new Vector2(-1f, -1f), new Vector2(-0.5f, -1.1f), new Vector2(1f, -1f), new Vector2(-1.6f, -0.6f), new Vector2(-1f, -0.4f), new Vector2(0.6f, -1.2f), new Vector2(-1.4f, 0.3f), new Vector2(1.2f, 0.3f), new Vector2(0f, 1.2f) };

        readonly Gremlins13Hunt _hunt;
        readonly WorldGame _game;
        readonly WorldUi _ui;
        readonly Live _l;
        readonly string _place;
        readonly Boss13Run _boss;
        int _hp { get { return _l.IsBoss ? _boss.HitsLeftTotal : _l.Hp; } set { if (!_l.IsBoss) _l.Hp = value; } }
        readonly Bark13 _bark = new Bark13();
        ShowScreen _screen;
        bool _opened, _finishing, _ended, _hadScreen;
        int _answers, _sparkle;
        string _status = "";
        float _statusUntil;
        RectTransform _barkBtn;
        ShowButton _barkButton;
        GameObject _prop;
        Vector3 _home;
        bool _framed;           // GREMFIX: the everyday framing is on (lens in, gremlin scaled)
        Vector3 _scale0;        // the gremlin's own root scale before the framing
        float _frameH;          // its framed height in metres

        public bool Active { get { return !_ended; } }
        /// <summary>The last hit landed and the rewards were given.</summary>
        public bool Finished { get; private set; }
        public bool BarkUsed { get { return _bark.Used; } }

        Gremlins13View _view;

        /// <summary>Test line: how clearly her, Bellatrix and the gremlin show now (percent of 9 samples each, -1 = not there) and how many characters are stepped aside.</summary>
        public string VisLine()
        {
            if (_view == null) return "WT_GREM13_VIS id=" + Id + " none";
            Transform dog = _game.Dog != null ? _game.Dog.transform : null;
            Transform ga = _l.A != null ? _l.A.transform : null;
            return "WT_GREM13_VIS id=" + Id + " player=" + _view.Measure(_game.Player.transform, dog, ga).ToString("0") + "(" + _view.Why + ")" + " dog=" + _view.Measure(dog, _game.Player.transform, ga).ToString("0") + " gremlin=" + _view.Measure(ga, _game.Player.transform, dog).ToString("0") + " aside=" + _view.HiddenNow + " vx=" + _view.ViewX(_game.Player.transform).ToString("0.00") + "/" + _view.ViewX(dog).ToString("0.00") + "/" + _view.ViewX(_l.A != null ? _l.A.transform : null).ToString("0.00");
        }

        public Gremlins13Battle(Gremlins13Hunt hunt, WorldGame game, WorldUi ui, Live l, string place)
        {
            _hunt = hunt; _game = game; _ui = ui; _l = l; _place = place;
            if (l.IsBoss) { if (l.Run == null) l.Run = new Boss13Run(l.Boss.Answers); _boss = l.Run; }
            else if (l.Hp < 0) l.Hp = Gremlins13Rules.Hits(l.Size, l.Wire);
        }

        string Id { get { return _l.Key; } }

        /// <summary>Questions come from the math modes (the show's own pick rules then mix in words, science and social studies, as in every show).</summary>
        public static string PickMode(string key, int salt)
        {
            MathConfig cfg = DataLoader.Math != null ? DataLoader.Math.Config : null;
            var ids = new List<string>();
            foreach (ModeInfo m in ModeList.All(cfg)) if (m.Kind == ModeInfo.Math) ids.Add(m.Id);
            if (ids.Count == 0) return "merch";
            int h = 17;
            foreach (char c in key) h = h * 31 + c;
            return ids[Mathf.Abs(h + salt) % ids.Count];
        }

        public void Start()
        {
            _game.BeginCard();      // stops her and freezes the world input for the moment of the switch
            G13Body g = _l.A;
            Vector3 gp = g.Position;
            Vector3 pp = _game.Player.transform.position;
            Vector3 dir = pp - gp; dir.y = 0f;
            float d = dir.magnitude;
            dir = d > 0.01f ? dir / d : Vector3.back;
            float want = _l.IsBoss ? 3.2f : 1.8f * Mathf.Max(1f, Gremlins13Rules.Scale(_l.Size));
            // the clear side (P1): the play camera looks along +z with the panel on the right, so she stands in front of the gremlin and a little to its left (toward the lens), Bellatrix to her left:
            // the three read side by side in the left half of the screen. The first free spot of a short list; when none is free she keeps her own side.
            Vector3 q = pp;
            bool placed = false;
            foreach (Vector2 c in ClearSides)
            {
                Vector3 t = gp + new Vector3(c.x * Mathf.Min(1.2f, want * 0.62f), 0f, c.y * want * 0.8f); t.y = pp.y;
                if (Obstacle.IsBlocked(t, 0.35f)) continue;
                q = t; placed = true; break;
            }
            if (!placed && (d < want - 0.5f || d > want + 0.8f))
            {
                q = gp + dir * want; q.y = pp.y;
                placed = !Obstacle.IsBlocked(q, 0.35f);
            }
            if (placed)
            {
                _game.Player.Place(q);
                if (_game.Dog != null) { Vector3 dp = _game.Player.transform.position + (_l.IsBoss ? new Vector3(-0.6f, 0f, -0.2f) : new Vector3(-0.45f, 0f, -0.05f)); dp.y = _game.Dog.transform.position.y; _game.Dog.transform.position = dp; }
            }
            _home = gp;
            _game.Player.Face(gp);
            if (!_l.IsBoss) Frame(g);
            Debug.Log("WT_GREM13 battle start id=" + Id + " hits=" + _hp + (_l.IsBoss ? " phases=" + _boss.Phases : " size=" + _l.Size + " kind=" + (_l.Wire ? "wire" : "fuzz")));
            g.Bounce();
            BattleSkin.Set(_l.Title, "Strum!");   // the panel's card label names the gremlin, the button reads Strum!
            _view = new Gremlins13View(_game.Cam, _game.Player.transform, _game.Dog != null ? _game.Dog.transform : null, _l.A);
            _game.OpenHostedPanel(OpenRound);
            _opened = true;
            if (_boss != null && _boss.Hidden) _hunt.StartCoroutine(HideRoutine());   // she came back while it was hiding
            BuildBarkButton();
        }

        /// <summary>
        /// GREMFIX: frames an everyday gremlin's battle. The lens moves in, the gremlin is scaled to about half her height, and it hops to her right (the open side), facing her and Bellatrix,
        /// who stand in the left third. Bosses keep their own framing (never called for them).
        /// </summary>
        void Frame(G13Body g)
        {
            float her = BattleFrame.HeightOf(_game.Player.transform), h = BattleFrame.HeightOf(g.transform);
            _scale0 = g.transform.localScale;
            float k = BattleFrame.Fit(h, her, BattleFrame.Fraction((int)_l.Size));
            g.transform.localScale = _scale0 * k;
            _frameH = h > 0.05f ? h * k : BattleFrame.DefaultHeight * BattleFrame.Fraction((int)_l.Size);
            _framed = true;
            if (_game.Follow != null) { _game.Follow.BattleZoom = BattleFrame.CamZoom; _game.Follow.alsoClear.Clear(); _game.Follow.alsoClear.Add(g.transform); if (_game.Dog != null) _game.Follow.alsoClear.Add(_game.Dog.transform); }
            Vector3? spot = BattleFrame.SideSpot(_game.Player.transform.position, WorldTour.World.MouseLook.StandardRight(_game.Cam != null ? _game.Cam.transform.right : Vector3.right), v => Obstacle.IsBlocked(v, 0.35f));   // LOOK1
            if (spot.HasValue) _hunt.StartCoroutine(BattleFrame.Hop(g.transform, spot.Value, _game.Player.transform, 0.55f));
            else BattleFrame.Turn(g.transform, _game.Player.transform);
            Debug.Log("WT_GREM13 frame id=" + Id + " scale=" + k.ToString("0.00", CultureInfo.InvariantCulture) + " height=" + _frameH.ToString("0.00", CultureInfo.InvariantCulture) + " her=" + her.ToString("0.00", CultureInfo.InvariantCulture) + " hop=" + (spot.HasValue ? 1 : 0));
        }

        /// <summary>GREMFIX: the lens goes back; with <paramref name="restore"/> (she walked away or the battle was dropped) the gremlin is its size again and hops back to where it was.</summary>
        void Unframe(bool restore)
        {
            if (!_framed) return;
            _framed = false;
            if (_game != null && _game.Follow != null) { _game.Follow.BattleZoom = 1f; _game.Follow.alsoClear.Clear(); }
            if (!restore || _l.A == null || _l.A.Gone) return;
            _l.A.transform.localScale = _scale0;
            Vector3 home = _home;
            if (_hunt != null && _l.A.gameObject.activeInHierarchy) _hunt.StartCoroutine(BattleFrame.Hop(_l.A.transform, home, _game.Player != null ? _game.Player.transform : null, 0.4f));
            else _l.A.transform.position = home;
        }

        void OpenRound() { OpenShow(false); }

        void OpenShow(bool replace)
        {
            Action<ShowScreen> started = s =>
            {
                if (s == null) return;
                _screen = s; _hadScreen = true;
                if (WorldGame.TestMode) { var counts = new System.Collections.Generic.Dictionary<string, int>(); foreach (var sl in s.Engine.Queue) { string tn = sl.Item.GetType().Name; int c; counts.TryGetValue(tn, out c); counts[tn] = c + 1; } var sbm = new System.Text.StringBuilder("WT_GREM13 mix"); foreach (var kv in counts) sbm.Append(' ').Append(kv.Key).Append('=').Append(kv.Value); Debug.Log(sbm.ToString()); }
                s.Engine.Raised += OnEvent;
                s.Finished += OnRoundFinished;
            };
            ShowScreen.Started += started;
            try
            {
                int length = _l.IsBoss ? 14 : Mathf.Max(6, _hp + 3);
                var req = new ShowRequest
                {
                    ModeId = PickMode(Id, WorldGame.TestMode ? 0 : (int)Time.unscaledTime), VenueId = _place == "hub" ? Venues.First : _place, Length = length, Gig = true, Store = Boot.Store,
                    Eyebrow = _l.IsBoss ? "Jam battle " + (char)0x2736 + " " + _l.Boss.Name : "Jam battle", SongWord = "answer"
                };
                DogHosts.OpenWithDog(_ui.Stack, () => ShowScreen.Open(_ui.Stack, req, replace));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[gremlins13] could not open the round: " + e.Message);
                _ui.Stack.PopToRoot();
            }
            finally { ShowScreen.Started -= started; }
        }

        void OnEvent(ShowEvent e)
        {
            if (_ended || _finishing) return;
            switch (e.Kind)
            {
                case ShowEventKind.ItemStarted:
                    Debug.Log("WT_GREM13 q kind=" + (e.Slot != null && e.Slot.Item != null ? e.Slot.Item.GetType().Name : "?") + " id=" + Id);
                    break;
                case ShowEventKind.Answered:
                    OnAnswered(e.Win == WinKind.Clean);
                    break;
                case ShowEventKind.WrongTry:
                case ShowEventKind.Revealed:
                    _l.A.Cheeky();     // costs nothing: it sticks its tongue out and "takes a sparkle", which comes back when she wins
                    _sparkle++;
                    SetStatus("cheeky! it took a sparkle", 2.2f);
                    break;
            }
        }

        void OnAnswered(bool first)
        {
            _answers++;
            if (!_l.IsBoss)
            {
                _hp = Gremlins13Rules.HitsLeft(_hp);
                Debug.Log("WT_GREM13 hit id=" + Id + " hp=" + _hp + " first=" + (first ? 1 : 0));
                Chord(Gremlins13Rules.Strength(first));
                if (Gremlins13Rules.IsFinished(_hp)) { _finishing = true; _hunt.StartCoroutine(FinishRoutine()); }
                return;
            }
            Boss13Event ev = _boss.Answer();
            if (ev == Boss13Event.Found)
            {
                Debug.Log("WT_GREM13 boss found id=" + _l.Boss.Id + " phase=" + _boss.Phase);
                _hunt.StartCoroutine(FoundRoutine());
                return;
            }
            Debug.Log("WT_GREM13 hit id=" + Id + " hp=" + _hp + " first=" + (first ? 1 : 0));
            Chord(Gremlins13Rules.Strength(first));
            if (ev == Boss13Event.PhaseDone)
            {
                Debug.Log("WT_GREM13 boss phase id=" + _l.Boss.Id + " phase=" + _boss.Phase);
                _hunt.StartCoroutine(HideRoutine());
            }
            else if (ev == Boss13Event.Defeated) { _finishing = true; _hunt.StartCoroutine(FinishRoutine()); }
        }

        /// <summary>She strums: Star cheers, a burst of notes and light flies to the gremlin and it wobbles and shrinks.</summary>
        void Chord(float strength)
        {
            if (_game.Player != null) AnimSafe.Trigger(_game.Player.animator, "Cheer");
            Vector3 at = _l.A.Position + Vector3.up * (_l.IsBoss ? 1f : _framed ? _frameH * 0.55f : 0.5f * Gremlins13Rules.Scale(_l.Size));
            Confetti.Burst(at, strength >= 1f ? 70 : 36);
            _hunt.StartCoroutine(Flash(at));
            _l.A.Hit(strength);
        }

        IEnumerator Flash(Vector3 at)
        {
            var go = new GameObject("Gremlins13Flash");
            go.transform.position = at + Vector3.up * 0.3f;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.86f, 0.5f); l.range = 4f; l.intensity = 5f; l.shadows = LightShadows.None;
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime) { if (l == null) yield break; l.intensity = 5f * (1f - t / 0.3f); yield return null; }
            UnityEngine.Object.Destroy(go);
        }

        // ---------- the boss hides behind an amp between its phases ----------

        IEnumerator HideRoutine()
        {
            yield return new WaitForSecondsRealtime(0.7f);
            if (_ended) yield break;
            G13Body g = _l.A;
            Vector3 spot = HideSpot();
            _prop = MakeAmp(spot);
            g.transform.position = spot + (_game.Player.transform.position - spot).normalized * -0.25f;
            g.Hide(true);
            yield return new WaitForSecondsRealtime(0.8f);   // it ducks down, then sits behind the amp
            if (_ended) yield break;
            g.transform.position = spot + (_game.Player.transform.position - spot).normalized * -0.25f;
            g.gameObject.SetActive(false);   // behind the amp: only the amp shows
            SetStatus("it is hiding! answer to find it", 600f);
        }

        IEnumerator FoundRoutine()
        {
            G13Body g = _l.A;
            if (_prop != null)
            {
                Vector3 p = _prop.transform.position;
                for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime) { if (_prop == null) break; _prop.transform.position = p + new Vector3(Mathf.Sin(t * 60f) * 0.05f, 0f, 0f); yield return null; }
                if (_prop != null) UnityEngine.Object.Destroy(_prop);
                _prop = null;
            }
            if (_ended) yield break;
            g.gameObject.SetActive(true);
            g.Hide(false);
            g.Bounce();
            Confetti.Burst(g.Position + Vector3.up, 40);
            SetStatus("found it! phase " + _boss.Phase + " of " + _boss.Phases, 2.5f);
        }

        /// <summary>A free spot about 3 m from her, to the left or right of the line to the boss's home (the camera sees both).</summary>
        Vector3 HideSpot()
        {
            Vector3 pp = _game.Player.transform.position; pp.y = 0f;
            Vector3 to = _home - pp; to.y = 0f;
            Vector3 dir = to.sqrMagnitude > 0.01f ? to.normalized : Vector3.forward;
            int side = _boss.Phase % 2 == 0 ? 1 : -1;
            for (int k = 0; k < 10; k++)
            {
                float ang = side * (60f + (k % 5) * 12f) * (k < 5 ? 1f : -1f);
                for (float r = 3.4f; r >= 2.2f; r -= 0.4f)
                {
                    Vector3 q = pp + Quaternion.Euler(0f, ang, 0f) * dir * r;
                    if (!Obstacle.IsBlocked(q, 0.6f)) return q;
                }
            }
            return _home;
        }

        /// <summary>The amp the boss hides behind: a dark cabinet with a grille and two knobs (primitives; plain stand-in art).</summary>
        GameObject MakeAmp(Vector3 at)
        {
            GameObject ampPrefab = Resources.Load<GameObject>("Grem13/grem13_amp");
            GameObject root;
            if (ampPrefab != null)
            {
                root = UnityEngine.Object.Instantiate(ampPrefab, at, Quaternion.identity);
                Vector3 f2 = _game.Player.transform.position - at; f2.y = 0f;
                if (f2.sqrMagnitude > 0.01f) root.transform.rotation = Quaternion.LookRotation(f2.normalized, Vector3.up);
                return root;
            }
            Debug.Log("WT_GREM13 fallback prefab=Grem13/grem13_amp (primitive amp)");
            root = new GameObject("Gremlins13Amp");
            Material tpl = ColorTemplate();
            root.transform.position = at;
            Vector3 face = _game.Player.transform.position - at; face.y = 0f;
            if (face.sqrMagnitude > 0.01f) root.transform.rotation = Quaternion.LookRotation(face.normalized, Vector3.up);
            Part(root.transform, new Vector3(0f, 0.55f, 0f), new Vector3(1.1f, 1.1f, 0.55f), new Color(0.16f, 0.15f, 0.2f), tpl);
            Part(root.transform, new Vector3(0f, 0.5f, 0.29f), new Vector3(0.8f, 0.7f, 0.06f), new Color(0.78f, 0.7f, 0.5f), tpl);
            Part(root.transform, new Vector3(-0.3f, 0.98f, 0.29f), new Vector3(0.12f, 0.12f, 0.06f), new Color(0.9f, 0.85f, 0.7f), tpl);
            Part(root.transform, new Vector3(0.3f, 0.98f, 0.29f), new Vector3(0.12f, 0.12f, 0.06f), new Color(0.9f, 0.85f, 0.7f), tpl);
            return root;
        }

        /// <summary>A lit material from something already on screen (her clothes), for the amp's plain colours.</summary>
        Material ColorTemplate()
        {
            Transform[] roots = { _game.Player != null ? _game.Player.transform : null, _l.A != null ? _l.A.transform : null };
            foreach (Transform t in roots)
            {
                if (t == null) continue;
                foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
                    foreach (Material m in r.sharedMaterials)
                        if (m != null && m.shader != null && m.HasProperty("_BaseColor") && m.shader.name.IndexOf("Lit", System.StringComparison.OrdinalIgnoreCase) >= 0 && m.shader.name.IndexOf("Particles", System.StringComparison.OrdinalIgnoreCase) < 0) return m;
            }
            return null;
        }

        static void Part(Transform parent, Vector3 pos, Vector3 scale, Color c, Material tpl)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            var r = g.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (tpl != null) { var m = new Material(tpl); if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null); r.sharedMaterial = m; }   // a material the build certainly has (the default primitive material is stripped from the web build: it shows magenta)
            r.material.color = c;
            if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", c);
        }

        // ---------- the bark ----------

        void BuildBarkButton()
        {
            RectTransform root = _ui.CanvasRect;
            _barkBtn = ShowUi.Rect("Gremlins13Bark", root);
            ShowUi.Place(_barkBtn, new Vector2(0f, 0f), new Vector2(230f, 62f), new Vector2(150f, 100f));
            _barkButton = ShowUi.Button(_ui.Assets != null ? _ui.Assets.buttonPrefab : null, _barkBtn, "BarkButton", BarkText, false, () => Bark());
            ShowUi.Stretch(_barkButton.Rect);
            if (TouchMode.On || BubbleClearOfBarkOnDesktop) _ui.BubbleKeepAbove = BarkTop + BarkClear;   // ART-B: riff's bubble is no longer clipped by the button
        }

        /// <summary>Bellatrix barks: once per battle, it stuns the gremlin for a moment and shows a free hint for the question on screen.</summary>
        public bool Bark()
        {
            if (_ended || _finishing || !_opened || !_hadScreen || _screen == null) return false;
            if (!_bark.TryUse()) return false;
            bool hint = _screen.ShowFreeHint();
            Debug.Log("WT_GREM13 bark id=" + Id + " hint=" + (hint ? 1 : 0));
            Sfx.Play(SfxId.Pop);
            _l.A.Stun();
            _hunt.StartCoroutine(StunRoutine());
            SetStatus(hint ? "woof! Bellatrix stunned it and showed a hint" : "woof! Bellatrix stunned it", 2.8f);
            if (_barkButton != null) { _barkButton.Interactable = false; _barkButton.SetText("barked!"); }
            return true;
        }

        /// <summary>The stun: the gremlin wobbles dizzily with a ring of sparks for a second and a half.</summary>
        IEnumerator StunRoutine()
        {
            Transform t = _l.A != null ? _l.A.transform : null;
            if (t == null) yield break;
            if (_l.A.Real) { Confetti.Burst(_l.A.Position + Vector3.up * 1.2f, 30); yield break; }   // the real look has its own stun animation
            Quaternion rot = t.rotation;
            Vector3 at = _l.A.Position + Vector3.up * (_framed && !_l.IsBoss ? _frameH * 0.9f : 0.9f * (_l.IsBoss ? 2f : Gremlins13Rules.Scale(_l.Size)));
            Confetti.Burst(at, 30);
            for (float s = 0f; s < 1.5f; s += Time.unscaledDeltaTime)
            {
                if (t == null) yield break;
                t.rotation = rot * Quaternion.Euler(0f, 0f, Mathf.Sin(s * 18f) * 12f * (1f - s / 1.5f));
                yield return null;
            }
            if (t != null) t.rotation = rot;
        }

        // ---------- the end ----------

        IEnumerator FinishRoutine()
        {
            yield return new WaitForSecondsRealtime(0.9f);          // the last hit lands first
            if (_ended) yield break;
            if (_ui.Stack != null) _ui.Stack.PopToRoot();           // WorldGame ends the panel when the stack is back at its root
            float waited = 0f;
            while (!_game.IsFree && waited < 5f) { waited += Time.unscaledDeltaTime; yield return null; }
            _ended = true;
            Cleanup();
            Unframe(false);     // it pops where it stands; only the lens goes back
            G13Reward r; G13BossReward br;
            _hunt.Finish(_l, out r, out br);
            Finished = true;
            Debug.Log("WT_GREM13 battle end id=" + Id + " reason=won answers=" + _answers + " sparkle=" + _sparkle);
            Reward(r, br);
        }

        void Reward(G13Reward r, G13BossReward br)
        {
            _game.BeginCard();
            string who, line, sub;
            if (_l.IsBoss)
            {
                who = _l.Boss.Name;
                line = br.Beaten || br.Coins > 0 || br.Sticker || br.Trophy || br.Wear ? "you win! it scurries off, giggling." : "you outplayed it again!";
                var got = new List<string>();
                if (br.Coins > 0) got.Add(br.Coins + " coins");
                if (br.Sticker) got.Add("a sticker");
                if (br.Trophy) got.Add("a trophy for your home");
                if (br.Wear)
                {
                    AvatarItem it = AvatarCatalogue.ById(_l.Boss.WearId);
                    got.Add(it != null ? it.Name : "something to wear");
                }
                sub = got.Count > 0 ? "you got " + string.Join(", ", got.ToArray()) + "." : "nothing new this time. you already have its prizes.";
            }
            else
            {
                who = "static gremlin";
                line = r.NewClear ? "oops, you got me! scurrying off." : "you got me again! nice jam.";
                sub = (r.Coins > 0 ? "+" + r.Coins + " coins. " : "") + (_sparkle > 0 ? "your " + _sparkle + (_sparkle == 1 ? " sparkle is" : " sparkles are") + " back. " : "") + "static cleared here: " + r.ClearedHere + ".";
            }
            var buttons = new List<DialogButton> { new DialogButton { Label = _l.IsBoss ? "hooray" : "nice", OnClick = _game.EndCard, OnEscape = _game.EndCard } };
            _ui.OpenDialog(who, line, sub, buttons, null);
        }

        void OnRoundFinished(ShowResult r)
        {
            // the round ran out before the last hit (a few misses at the end): another round carries on, in place of the finished one
            if (_ended || _finishing) return;
            OpenShow(true);
        }

        void SetStatus(string s, float seconds) { _status = s; _statusUntil = Time.unscaledTime + seconds; }

        void Cleanup()
        {
            BattleSkin.Clear();
            if (_view != null) { _view.End(); _view = null; }
            if (_barkBtn != null) { UnityEngine.Object.Destroy(_barkBtn.gameObject); _barkBtn = null; }
            if (_ui != null) _ui.BubbleKeepAbove = 0f;   // ART-B
            if (_prop != null) { UnityEngine.Object.Destroy(_prop); _prop = null; }
            if (_ui != null) _ui.SetPin("grem13_hp", "", Vector2.zero, false);
            if (_l.A != null && !_l.A.gameObject.activeSelf && !_l.A.Gone) _l.A.gameObject.SetActive(true);
        }

        /// <summary>The line over the gremlin: how many answers are left (and the boss's phase), or what just happened.</summary>
        string PinText()
        {
            if (Time.unscaledTime < _statusUntil && _status.Length > 0) return _status;
            if (_l.IsBoss) return _boss.Hidden ? "find it!" : "phase " + _boss.Phase + " of " + _boss.Phases + ": " + _boss.HitsLeftInPhase + " to go";
            return _hp + (_hp == 1 ? " answer to go" : " answers to go");
        }

        /// <summary>Called every frame while the battle is active: the line over the gremlin, F2 barks, Escape walks away, and so does the panel closing by its button.</summary>
        public void Tick()
        {
            if (_ended || _opened == false) return;
            if (_view != null) _view.Tick();
            Keyboard kb = Keyboard.current;
            if (!_finishing && _ui != null && _game.Cam != null && _l.A != null)
            {
                float h = _framed && !_l.IsBoss ? _frameH + 0.3f : (_l.IsBoss ? 2f : Gremlins13Rules.Scale(_l.Size)) * 1.35f + (_l.IsBoss ? 0.9f : 0f);
                Vector3 anchor = _prop != null ? _prop.transform.position + Vector3.up * 1.4f : _l.A.Position + Vector3.up * h;
                Vector3 sp = _game.Cam.WorldToScreenPoint(anchor);
                if (_l.IsBoss) { Cam37Keep.OfferBattle("grem13_boss", _l.A.Position + Vector3.up * 0.1f, _l.A.Position + Vector3.up * h); if (_game.Dog != null) Cam37Keep.OfferBattle("grem13_dog", _game.Dog.transform.position + Vector3.up * 0.1f, _game.Dog.transform.position + Vector3.up * 1.0f); }   // CAM37
                _ui.SetPin("grem13_hp", PinText(), sp, sp.z > 0f && sp.x > 100f && sp.x < Screen.width - 100f);
            }
            if (_finishing) return;
            if (kb != null && kb.f2Key.wasPressedThisFrame) Bark();
            if (kb != null && kb.escapeKey.wasPressedThisFrame && _hadScreen && _screen != null && !_ui.DialogOpen) { _ui.Stack.PopToRoot(); }
            if (!_hadScreen) return;
            // the panel closed (the x button, Escape, or the stack went back to its root): the screen object is destroyed
            if (_screen == null || !_ui.PanelOpen)
            {
                _ended = true;
                Cleanup();
                Unframe(true);
                Debug.Log("WT_GREM13 battle end id=" + Id + " reason=walked hp=" + _hp + " answers=" + _answers);
                _hunt.WalkedAway(_l);
            }
        }

        /// <summary>The scene unloaded or a test reset ended it from outside.</summary>
        public void Abandon()
        {
            if (_ended) return;
            _ended = true;
            Cleanup();
            if (_framed && _l.A != null && !_l.A.Gone) { _l.A.transform.localScale = _scale0; _l.A.transform.position = _home; }
            Unframe(false);
            if (_hadScreen && _screen != null && _ui != null && _ui.Stack != null) _ui.Stack.PopToRoot();
        }
    }
}
