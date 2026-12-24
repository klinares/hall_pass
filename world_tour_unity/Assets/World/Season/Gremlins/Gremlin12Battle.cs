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
using WorldTour.World.Gameplay;
using WorldTour.World.Graphics;

namespace WorldTour.World.Gremlins
{
    /// <summary>
    /// Stage 12X gremlins (GREMCODE): one jam battle with one gremlin. The existing question panel opens on the right (a ShowScreen docked as a gig is: the same adaptive decks, levels, coins and,
    /// in the real game, the same subject mix as shows) and the gremlin bounces on the left beside her. Each right answer is a power chord that hits it (first try one step harder, a hinted or
    /// late answer still hits); a wrong try or a shown answer costs nothing and the gremlin gets cheeky. Three hits finish it: the panel closes, it pops, the ornament and a few coins are hers
    /// (<see cref="Gremlin12Hunt.Finish"/>). She can walk away at any time (Escape or the close button on the panel); nothing is lost and the gremlin stays. No timer, no way to lose.
    /// A plain class driven by <see cref="Gremlin12Hunt"/>. Log lines: WT_GREM battle start / hit / end.
    /// </summary>
    public sealed class Gremlin12Battle
    {
        /// <summary>Songs in the round: enough for three hits even with a few misses; the panel closes at the third hit.</summary>
        public const int RoundLength = 6;

        readonly Gremlin12Hunt _hunt;
        readonly WorldGame _game;
        readonly WorldUi _ui;
        readonly Gremlin12Actor _g;
        ShowScreen _screen;
        bool _opened, _finishing, _ended, _hadScreen;
        int _answers;
        bool _framed;           // GREMFIX: lens in, thief scaled
        Vector3 _scale0, _home;
        float _frameH;

        static readonly Vector2[] ClearSides = { new Vector2(-1f, -1f), new Vector2(-0.5f, -1.1f), new Vector2(1f, -1f), new Vector2(-1.6f, -0.6f), new Vector2(-1f, -0.4f), new Vector2(0.6f, -1.2f), new Vector2(-1.4f, 0.3f), new Vector2(1.2f, 0.3f), new Vector2(0f, 1.2f) };
        Gremlin12View _view;

        /// <summary>Test line: how clearly her, Bellatrix and the gremlin show (percent of 9 samples each).</summary>
        public string VisLine()
        {
            if (_view == null) return "WT_GREM_VIS id=" + _g.Id + " none";
            Transform dog = _game.Dog != null ? _game.Dog.transform : null, ga = _g.transform, pl = _game.Player.transform;
            string a = _view.Measure(pl, dog, ga).ToString("0") + "(" + _view.Why + ")";
            string d = _view.Measure(dog, pl, ga).ToString("0") + "(" + _view.Why + ")";
            string g = _view.Measure(ga, pl, dog).ToString("0") + "(" + _view.Why + ")";
            return "WT_GREM_VIS id=" + _g.Id + " player=" + a + " dog=" + d + " gremlin=" + g + " aside=" + _view.HiddenNow + " vx=" + _view.ViewX(pl).ToString("0.00") + "/" + _view.ViewX(dog).ToString("0.00") + "/" + _view.ViewX(ga).ToString("0.00") + " gpos=" + ga.position.x.ToString("0.0") + ":" + ga.position.z.ToString("0.0") + " ppos=" + pl.position.x.ToString("0.0") + ":" + pl.position.z.ToString("0.0");
        }

        void EndView() { if (_view != null) { _view.End(); _view = null; } }

        public bool Active { get { return !_ended; } }
        public Gremlin12Actor Gremlin { get { return _g; } }

        public Gremlin12Battle(Gremlin12Hunt hunt, WorldGame game, WorldUi ui, Gremlin12Actor g)
        {
            _hunt = hunt; _game = game; _ui = ui; _g = g;
        }

        /// <summary>The math mode this gremlin's questions come from (the show's own pick rules then mix in science and social studies in the real game).</summary>
        public static string PickMode(int id, int salt)
        {
            MathConfig cfg = DataLoader.Math != null ? DataLoader.Math.Config : null;
            var ids = new List<string>();
            foreach (ModeInfo m in ModeList.All(cfg)) if (m.Kind == ModeInfo.Math) ids.Add(m.Id);
            if (ids.Count == 0) return "merch";
            return ids[Mathf.Abs(id + salt) % ids.Count];
        }

        public void Start()
        {
            _game.BeginCard();      // stops her and freezes the world input for the moment of the switch
            Vector3 gp = _g.Position;
            Vector3 pp = _game.Player.transform.position;
            Vector3 dir = pp - gp; dir.y = 0f;
            float d = dir.magnitude;
            dir = d > 0.01f ? dir / d : Vector3.back;
            // the clear view (round 2): she stands in front of the gremlin and a little toward the lens, Bellatrix to her left, so the three read side by side in the left half of the screen
            const float want = 1.8f;
            bool placed = false;
            foreach (Vector2 c in ClearSides)
            {
                Vector3 t = gp + new Vector3(c.x * Mathf.Min(1.2f, want * 0.62f), 0f, c.y * want * 0.8f); t.y = pp.y;
                if (WorldTour.World.Obstacle.IsBlocked(t, 0.35f)) continue;
                _game.Player.Place(t); placed = true; break;
            }
            if (!placed && (d < 1.3f || d > 2.6f))
            {
                Vector3 q = gp + dir * 1.8f; q.y = pp.y;
                if (!WorldTour.World.Obstacle.IsBlocked(q, 0.35f)) { _game.Player.Place(q); placed = true; }
            }
            if (placed && _game.Dog != null) { Vector3 dp = _game.Player.transform.position + new Vector3(-0.45f, 0f, -0.05f); dp.y = _game.Dog.transform.position.y; _game.Dog.transform.position = dp; }
            _game.Player.Face(gp);
            Debug.Log("WT_GREM battle start id=" + _g.Id);
            BattleSkin.Untimed = true;   // GREMFIX: no quick-fire bar and no speed bonus in a jam battle
            Frame();
            _g.Bounce();
            _view = new Gremlin12View(_game.Cam, _game.Player.transform, _game.Dog != null ? _game.Dog.transform : null, _g);
            _game.OpenHostedPanel(OpenRound);
            _opened = true;
        }

        /// <summary>GREMFIX: the same framing as the stage 13 everyday battle: the lens moves in, the thief is scaled to about half her height and hops to her right, facing her and Bellatrix.</summary>
        void Frame()
        {
            float her = BattleFrame.HeightOf(_game.Player.transform), h = BattleFrame.HeightOf(_g.transform);
            _scale0 = _g.transform.localScale;
            float k = BattleFrame.Fit(h, her, BattleFrame.Fraction(0));
            _g.transform.localScale = _scale0 * k;
            _frameH = h > 0.05f ? h * k : BattleFrame.DefaultHeight * BattleFrame.Fraction(0);
            _framed = true;
            if (_game.Follow != null) { _game.Follow.BattleZoom = BattleFrame.CamZoom; _game.Follow.alsoClear.Clear(); _game.Follow.alsoClear.Add(_g.transform); if (_game.Dog != null) _game.Follow.alsoClear.Add(_game.Dog.transform); }
            _home = _g.Position;
            Vector3 camRight = WorldTour.World.MouseLook.StandardRight(_game.Cam != null ? _game.Cam.transform.right : Vector3.right);   // LOOK1: as seen once the view is back
            Vector3? spot = BattleFrame.SideSpot(_game.Player.transform.position, camRight, v => WorldTour.World.Obstacle.IsBlocked(v, 0.35f));
            // GREM1: no free ground beside her (spot 1's thief hides in a planter): it still hops in beside her. Left where it hid, it stood 1.8 m off and its right half went behind the question panel.
            if (!spot.HasValue) spot = BattleFrame.SideSpot(_game.Player.transform.position, camRight, null);
            if (spot.HasValue) _hunt.StartCoroutine(BattleFrame.Hop(_g.transform, spot.Value, _game.Player.transform, 0.55f));
            else BattleFrame.Turn(_g.transform, _game.Player.transform);
            Debug.Log("WT_GREM frame id=" + _g.Id + " scale=" + k.ToString("0.00", CultureInfo.InvariantCulture) + " height=" + _frameH.ToString("0.00", CultureInfo.InvariantCulture) + " her=" + her.ToString("0.00", CultureInfo.InvariantCulture) + " hop=" + (spot.HasValue ? 1 : 0));
        }

        /// <summary>GREMFIX: the lens goes back and the timer words are cleared; with <paramref name="restore"/> (she walked away or the battle was dropped) the thief is its size again and back where it was.</summary>
        void Unframe(bool restore)
        {
            BattleSkin.Untimed = false;
            if (!_framed) return;
            _framed = false;
            if (_game != null && _game.Follow != null) { _game.Follow.BattleZoom = 1f; _game.Follow.alsoClear.Clear(); }
            if (!restore || _g == null || _g.Gone) return;
            _g.transform.localScale = _scale0;
            if (_hunt != null && _g.gameObject.activeInHierarchy) _hunt.StartCoroutine(BattleFrame.Hop(_g.transform, _home, _game.Player != null ? _game.Player.transform : null, 0.4f));
            else _g.transform.position = _home;
        }

        void OpenRound() { OpenShow(false); }

        void OpenShow(bool replace)
        {
            Action<ShowScreen> started = s =>
            {
                if (s == null) return;
                _screen = s; _hadScreen = true;
                s.Engine.Raised += OnEvent;
                s.Finished += OnRoundFinished;
            };
            ShowScreen.Started += started;
            try
            {
                var req = new ShowRequest
                {
                    ModeId = PickMode(_g.Id, WorldGame.TestMode ? 0 : (int)Time.unscaledTime), VenueId = Venues.First, Length = RoundLength, Gig = true, Store = Boot.Store,
                    Eyebrow = "Jam battle " + (char)0x2736 + " ornament thief", SongWord = "answer"   // (lead, 12X) not the venue show's "Tour budget * coffee shop, song 1 of 6"
                };
                DogHosts.OpenWithDog(_ui.Stack, () => ShowScreen.Open(_ui.Stack, req, replace));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[gremlins] could not open the round: " + e.Message);
                _ui.Stack.PopToRoot();
            }
            finally { ShowScreen.Started -= started; }
        }

        void OnEvent(ShowEvent e)
        {
            if (_ended || _finishing) return;
            switch (e.Kind)
            {
                case ShowEventKind.Answered:
                {
                    bool first = e.Win == WinKind.Clean;
                    _g.HitsLeft = Gremlin12Rules.HitsLeft(_g.HitsLeft);
                    _answers++;
                    Debug.Log("WT_GREM hit id=" + _g.Id + " hp=" + _g.HitsLeft + " first=" + (first ? 1 : 0));
                    Chord(Gremlin12Rules.Strength(first));
                    if (Gremlin12Rules.IsFinished(_g.HitsLeft)) { _finishing = true; _hunt.StartCoroutine(FinishRoutine()); }
                    break;
                }
                case ShowEventKind.WrongTry:
                case ShowEventKind.Revealed:
                    _g.Cheeky();     // costs nothing: it sticks its tongue out
                    break;
            }
        }

        /// <summary>She strums: Star cheers, a burst of notes and light flies to the gremlin and it wobbles and shrinks.</summary>
        void Chord(float strength)
        {
            if (_game.Player != null) AnimSafe.Trigger(_game.Player.animator, "Cheer");
            Vector3 at = _g.Position + Vector3.up * (_framed ? _frameH * 0.55f : 0.5f);
            Confetti.Burst(at, strength >= 1f ? 70 : 36);
            _hunt.StartCoroutine(Flash(at));
            _g.Hit(strength);
        }

        IEnumerator Flash(Vector3 at)
        {
            var go = new GameObject("Gremlin12Flash");
            go.transform.position = at + Vector3.up * 0.3f;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.86f, 0.5f); l.range = 4f; l.intensity = 5f; l.shadows = LightShadows.None;
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime) { if (l == null) yield break; l.intensity = 5f * (1f - t / 0.3f); yield return null; }
            UnityEngine.Object.Destroy(go);
        }

        IEnumerator FinishRoutine()
        {
            yield return new WaitForSecondsRealtime(0.9f);          // the last hit lands first
            if (_ended) yield break;
            if (_ui.Stack != null) _ui.Stack.PopToRoot();           // WorldGame ends the panel when the stack is back at its root
            float waited = 0f;
            while (!_game.IsFree && waited < 5f) { waited += Time.unscaledDeltaTime; yield return null; }
            _ended = true;
            EndView(); Unframe(false);
            Gremlin12Reward r = _hunt.Finish(_g);
            Debug.Log("WT_GREM battle end id=" + _g.Id + " reason=won answers=" + _answers);
            Reward(r);
        }

        void Reward(Gremlin12Reward r)
        {
            int id = _g.Id;
            _game.BeginCard();
            int back = Gremlin12Rules.Returned(_game.WorldData.XmasOrnaments);
            string line = r.Complete ? "all six ornaments are back! the big tree glows, and the carolers sing."
                : r.NewOrnament ? "oops, you got me! here is your ornament, and some coins."
                : "you got me again! nice jam.";
            string sub = r.Complete ? "you got a star sticker and a tree topper for your home."
                : back + " of 6 ornaments are back on the tree.";
            var buttons = new List<DialogButton> { new DialogButton { Label = r.Complete ? "hooray" : "nice", OnClick = _game.EndCard, OnEscape = _game.EndCard } };
            _ui.OpenDialog("ornament thief", line, sub, buttons, null);
        }

        void OnRoundFinished(ShowResult r)
        {
            // the round ran out before the third hit (a few misses at the end): another round carries on, in place of the finished one
            if (_ended || _finishing || Gremlin12Rules.IsFinished(_g.HitsLeft)) return;
            OpenShow(true);
        }

        /// <summary>Called every frame while the battle is active: Escape walks away, and so does the panel closing by its button.</summary>
        public void Tick()
        {
            if (_ended || _finishing || !_opened) return;
            if (_view != null) _view.Tick();
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && _hadScreen && _screen != null && !_ui.DialogOpen) { _ui.Stack.PopToRoot(); }
            if (!_hadScreen) return;
            // the panel closed (the x button, Escape, or the stack went back to its root): the screen object is destroyed
            if (_screen == null || !_ui.PanelOpen)
            {
                _ended = true;
                Debug.Log("WT_GREM battle end id=" + _g.Id + " reason=walked hp=" + _g.HitsLeft + " answers=" + _answers);
                EndView(); Unframe(true);
                _hunt.WalkedAway(_g);
            }
        }

        /// <summary>The hub unloaded or a test reset ended it from outside.</summary>
        public void Abandon()
        {
            if (_ended) return;
            _ended = true;
            EndView(); if (_framed && _g != null && !_g.Gone) { _g.transform.localScale = _scale0; _g.transform.position = _home; } Unframe(false);
            if (_hadScreen && _screen != null && _ui != null && _ui.Stack != null) _ui.Stack.PopToRoot();
        }
    }
}
