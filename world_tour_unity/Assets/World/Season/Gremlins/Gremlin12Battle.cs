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
            if (d < 1.3f || d > 2.6f)
            {
                Vector3 q = gp + dir * 1.8f; q.y = pp.y;
                if (!WorldTour.World.Obstacle.IsBlocked(q, 0.35f)) _game.Player.Place(q);
            }
            _game.Player.Face(gp);
            Debug.Log("WT_GREM battle start id=" + _g.Id);
            _g.Bounce();
            _game.OpenHostedPanel(OpenRound);
            _opened = true;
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
            Vector3 at = _g.Position + Vector3.up * 0.5f;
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
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && _hadScreen && _screen != null && !_ui.DialogOpen) { _ui.Stack.PopToRoot(); }
            if (!_hadScreen) return;
            // the panel closed (the x button, Escape, or the stack went back to its root): the screen object is destroyed
            if (_screen == null || !_ui.PanelOpen)
            {
                _ended = true;
                Debug.Log("WT_GREM battle end id=" + _g.Id + " reason=walked hp=" + _g.HitsLeft + " answers=" + _answers);
                _hunt.WalkedAway(_g);
            }
        }

        /// <summary>The hub unloaded or a test reset ended it from outside.</summary>
        public void Abandon()
        {
            if (_ended) return;
            _ended = true;
            if (_hadScreen && _screen != null && _ui != null && _ui.Stack != null) _ui.Stack.PopToRoot();
        }
    }
}
