using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Phase 11A: life on the neighborhood hub. The townspeople (<see cref="Townsperson"/>) walk their loops; when she is near one, a tag shows their name
    /// ("gardener - e talk"), and E (or a click on them, from anywhere: she walks up first) stops them, they face her and say their one friendly line on a
    /// card with "bye" (Enter, Space, Escape or a click closes it). The hub's doors (her home, the boutique and the shops) are the shop code's (BoutiqueGame,
    /// HomeGame: empties ShopDoor_*), and the bus stop is the hub's ExitSpot (WorldGame). Log lines: WT_HUB_TALK; test only: WT_HUB_TARGETS.
    /// </summary>
    public sealed class HubGame : MonoBehaviour
    {
        public const float TalkRange = 2.3f;
        const int MaxTags = 3;

        WorldGame _game;
        WorldUi _ui;
        readonly List<Townsperson> _folk = new List<Townsperson>();
        readonly List<Vector3> _shown = new List<Vector3>();
        readonly List<Townsperson> _order = new List<Townsperson>();
        Townsperson _pending, _talking;
        Vector3 _aim;   // where the click walk to _pending is going
        int _follows;
        const int MaxFollows = 4;
        /// <summary>BUILD36: the person she clicked stands and waits for her. Off (?wt_test&amp;wt_folkwait=0) = they walk on and she follows up to four times.</summary>
        public static bool FolkWait = true;

        /// <summary>Who she is walking to after a click (null = nobody): that person waits; whoever was waiting before walks on.</summary>
        void Pend(Townsperson t)
        {
            if (_pending != null && _pending != t) _pending.Await(null);
            _pending = t;
            if (t != null && FolkWait && _game.Player != null) t.Await(_game.Player.transform);
        }

        void GiveUp(string why, float dp)
        {
            if (WorldGame.TestMode && _pending != null) Debug.Log("WT_HUB_GIVEUP who=" + _pending.displayName + " reason=" + why + " follows=" + _follows + " d=" + dp.ToString("0.00", CultureInfo.InvariantCulture));
            Pend(null);
        }
        float _nextTargets;
        bool _on;

        public void Init(WorldGame game, WorldUi ui)
        {
            _game = game; _ui = ui;
            var prev = WorldInput.ClickUsed;
            WorldInput.ClickUsed = p => OnClick(p) || (prev != null && prev(p));
            WorldInput.PersonProbe = PersonDistance;
            WorldInput.TapLog = WorldGame.TestMode;
        }

        /// <summary>After every scene loads (WorldGame.Bind): the townspeople of this scene, if it is the hub.</summary>
        public void PlaceLoaded(bool onHub)
        {
            for (int i = 0; i < _folk.Count; i++) if (_folk[i] != null) _ui.SetPin("t_" + i, "", Vector2.zero, false);
            _folk.Clear();
            Pend(null); _talking = null;
            string url = Application.absoluteURL ?? "";
            FolkWait = !(url.Contains("wt_test") && url.Contains("wt_folkwait=0"));
            _on = onHub;
            if (!onHub) return;
            _folk.AddRange(Object.FindObjectsByType<Townsperson>(FindObjectsSortMode.None));
            _folk.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            Debug.Log("WT_HUB_FOLK count=" + _folk.Count);
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        void Update()
        {
            if (!_on || _game == null || _folk.Count == 0) return;
            Camera cam = _game.Cam;
            if (WorldGame.TestMode && cam != null && Time.unscaledTime >= _nextTargets) { _nextTargets = Time.unscaledTime + 0.4f; try { LogTargets(cam); } catch (System.Exception) { Debug.Log("WT_TARGETS_SKIP hub"); } }
            if (!_game.IsFree || _game.Player == null)
            {
                if (_pending != null) GiveUp("card", -1f);
                if (_talking == null) for (int i = 0; i < _folk.Count; i++) _ui.SetPin("t_" + i, "", Vector2.zero, false);
                return;
            }
            Vector3 p = _game.Player.transform.position;
            Keyboard k = Keyboard.current;
            Townsperson nearest = null; float best = float.MaxValue;
            _order.Clear(); _order.AddRange(_folk);
            _order.Sort((a, b) => Flat(p, a.transform.position).CompareTo(Flat(p, b.transform.position)));
            _shown.Clear();
            if (_order.Count > 0 && Flat(p, _order[0].transform.position) <= TalkRange) { nearest = _order[0]; best = Flat(p, nearest.transform.position); }
            if (nearest != null)
            {
                Vector3 a0 = cam != null ? cam.WorldToScreenPoint(nearest.transform.position + Vector3.up * 2.35f) : Vector3.zero;
                WorldInput.OfferE("folk", best, "talk", new Vector2(a0.x, a0.y), false);   // 12.5 part 3: the one E arbiter
            }
            foreach (Townsperson t in _order)
            {
                float d = Flat(p, t.transform.position);
                int i = _folk.IndexOf(t);
                bool show = false;
                Vector3 sp = Vector3.zero;
                string text = t == nearest ? WorldInput.EText("folk", t.displayName) : t.displayName;
                if (cam != null && d < Townsperson.TagRange)   // 11A look review: only within a few steps
                {
                    // the nearest few tags only, never two that touch, never cut off at the edge (as the shop tags)
                    sp = cam.WorldToScreenPoint(t.transform.position + Vector3.up * 2.35f);
                    if (t == nearest) Cam37Keep.OfferBody("folk", t.transform.position + Vector3.up * 0.3f, t.transform.position + Vector3.up * 2.35f);   // CAM37
                    float w = Mathf.Clamp(40f + 14.5f * text.Length, 150f, 360f);
                    show = sp.z > 0f && sp.x > w * 0.5f + 20f && sp.x < Screen.width - w * 0.5f - 20f && sp.y > 60f && sp.y < Screen.height - 110f && _shown.Count < MaxTags;
                    if (show) foreach (Vector3 o in _shown) if (Mathf.Abs(o.x - sp.x) < (o.z + w) * 0.5f + 12f && Mathf.Abs(o.y - sp.y) < 64f) { show = false; break; }
                    if (show) _shown.Add(new Vector3(sp.x, sp.y, w));
                }
                _ui.SetPin("t_" + i, text, sp, show);
            }
            if (k != null && k.eKey.wasPressedThisFrame && nearest != null && WorldInput.EWins("folk")) { Pend(null); Talk(nearest); return; }   // 12.5 part 3: the one E arbiter
            if (_pending != null)
            {
                float dp = Flat(p, _pending.transform.position);
                if (dp <= TalkRange - 0.2f) { Townsperson t = _pending; Pend(null); Talk(t); }
                else if (_game.Player.HasTarget) { if (Flat(_game.Player.WalkTarget, _aim) > 0.1f) GiveUp("sent-elsewhere", dp); }   // she was sent somewhere else
                else if (Flat(p, _aim) > 0.5f) GiveUp("stopped-short", dp);   // stopped short (the keys, the stick, a card): the click is over
                else if (dp <= TalkRange + 1.5f) { Townsperson t = _pending; Pend(null); Talk(t); }
                else if (_follows < MaxFollows)
                {
                    _follows++;   // they walked on: follow them
                    if (WorldGame.TestMode) Debug.Log("WT_HUB_FOLLOW who=" + _pending.displayName + " n=" + _follows + " d=" + dp.ToString("0.00", CultureInfo.InvariantCulture));
                    WalkAfter(_pending);
                }
                else GiveUp("follow-limit", dp);
            }
        }

        /// <summary>Screen distance from a click to a person: to the line from their shins to the top of their head.</summary>
        public static float BodyDistance(Vector2 click, Vector2 low, Vector2 high)
        {
            Vector2 d = high - low;
            float t = d.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector2.Dot(click - low, d) / d.sqrMagnitude) : 0f;
            return Vector2.Distance(click, low + d * t);
        }

        void WalkAfter(Townsperson t)
        {
            _game.Player.WalkTo(t.transform.position);   // first: Pend holds them where she is now headed
            Pend(t);
            _aim = _game.Player.WalkTarget;
        }

        /// <summary>The townsperson a click at this screen point is for (within 7% of the screen height of the body), or null.</summary>
        Townsperson Pick(Vector2 screen, out float best)
        {
            Townsperson hit = null; best = Screen.height * 0.07f;
            Camera cam = _game.Cam;
            foreach (Townsperson t in _folk)
            {
                Vector3 a = cam.WorldToScreenPoint(t.transform.position + Vector3.up * 0.3f), b = cam.WorldToScreenPoint(t.transform.position + Vector3.up * 1.75f);
                if (a.z <= 0f || b.z <= 0f) continue;
                float d = BodyDistance(screen, a, b);   // the whole body counts, not two points on it
                if (d < best) { best = d; hit = t; }
            }
            return hit;
        }

        string NearestForLog(Vector2 screen)
        {
            float best = float.MaxValue; int at = -1; string body = "";
            for (int i = 0; i < _folk.Count; i++)
            {
                Vector3 w = _folk[i].transform.position;
                Vector3 a = _game.Cam.WorldToScreenPoint(w + Vector3.up * 0.3f), b = _game.Cam.WorldToScreenPoint(w + Vector3.up * 1.75f);
                if (a.z <= 0f || b.z <= 0f) continue;
                float d = BodyDistance(screen, a, b);
                if (d < best) { best = d; at = i; body = Mathf.RoundToInt(a.x) + ":" + Mathf.RoundToInt(Screen.height - a.y) + "-" + Mathf.RoundToInt(b.x) + ":" + Mathf.RoundToInt(Screen.height - b.y) + " world=" + w.x.ToString("0.0", CultureInfo.InvariantCulture) + ":" + w.z.ToString("0.0", CultureInfo.InvariantCulture); }
            }
            return "folk=" + at + " px=" + Mathf.RoundToInt(best) + " body=" + body;
        }

        float PersonDistance(Vector2 screen)
        {
            if (!_on || _folk.Count == 0 || _game == null || !_game.IsFree || _game.Cam == null) return float.MaxValue;
            float best;
            return Pick(screen, out best) != null ? best : float.MaxValue;
        }

        bool OnClick(Vector2 screen)
        {
            if (!_on || _folk.Count == 0 || _game == null || !_game.IsFree || _game.Cam == null) return false;
            float best;
            Townsperson hit = Pick(screen, out best);
            if (hit == null && WorldGame.TestMode) Debug.Log("WT_HUB_MISS " + NearestForLog(screen));
            if (hit == null) { if (_pending != null) GiveUp("clicked-elsewhere", -1f); return false; }   // a click somewhere else ends the walk to a person
            if (WorldGame.TestMode) Debug.Log("WT_HUB_CLICK who=" + hit.displayName + " px=" + Mathf.RoundToInt(best).ToString(CultureInfo.InvariantCulture));
            // 12.2 (FIX12): a click nearer the wardrobe's own click point than any townsperson's is the wardrobe's (WorldShop takes it next)
            if (WorldShop.Instance != null && WorldShop.Instance.ClickDistance(screen) < best) return false;
            if (Flat(_game.Player.transform.position, hit.transform.position) <= TalkRange - 0.2f) { Talk(hit); return true; }
            _follows = 0;
            WalkAfter(hit);
            return true;
        }

        void Talk(Townsperson t)
        {
            _talking = t;
            t.Await(null);
            for (int i = 0; i < _folk.Count; i++) _ui.SetPin("t_" + i, "", Vector2.zero, false);
            _game.BeginCard();
            t.Hold(_game.Player.transform);
            _game.Player.Face(t.transform.position);
            Debug.Log("WT_HUB_TALK who=" + t.displayName);
            var buttons = new List<DialogButton> { new DialogButton { Label = "bye", OnClick = EndTalk, OnEscape = EndTalk } };
            Vector2? head = null;
            if (_game.Cam != null) { Vector3 s = _game.Cam.WorldToScreenPoint(t.transform.position + Vector3.up * 2.2f); if (s.z > 0f) head = new Vector2(s.x, s.y); }
            _ui.OpenDialog(t.displayName, SeasonLines.ForFolk(t.displayName) ?? t.line, null, buttons, head);   // 12X.1: the season's line while the season is on
        }

        void EndTalk()
        {
            if (_talking != null) _talking.Hold(null);
            _talking = null;
            _game.EndCard();
        }

        void LogTargets(Camera cam)
        {
            var sb = new System.Text.StringBuilder("WT_HUB_TARGETS");
            for (int i = 0; i < _folk.Count; i++)
            {
                Vector3 w = _folk[i].transform.position;
                Vector3 s = cam.WorldToScreenPoint(w + Vector3.up * 1.2f);
                sb.Append(' ').Append("folk").Append(i).Append('=')
                  .Append(Mathf.RoundToInt(s.x).ToString(CultureInfo.InvariantCulture)).Append(':').Append(Mathf.RoundToInt(Screen.height - s.y).ToString(CultureInfo.InvariantCulture))
                  .Append(':').Append(w.x.ToString("0.0", CultureInfo.InvariantCulture)).Append(':').Append(w.z.ToString("0.0", CultureInfo.InvariantCulture))
                  .Append(':').Append(s.z > 0f ? "on" : "off");
            }
            foreach (string n in new[] { "ShopDoor_home", "ShopDoor_boutique", "ShopDoor_furniture", "ShopDoor_music", "ShopDoor_pets", "ExitSpot" })
            {
                GameObject g = GameObject.Find(n);
                if (g == null) continue;
                Transform stand = g.transform.Find("Stand");
                Vector3 w = stand != null ? stand.position : g.transform.position;
                sb.Append(' ').Append(n).Append('=').Append(g.transform.position.x.ToString("0.0", CultureInfo.InvariantCulture)).Append(':').Append(g.transform.position.z.ToString("0.0", CultureInfo.InvariantCulture))
                  .Append(':').Append(w.x.ToString("0.0", CultureInfo.InvariantCulture)).Append(':').Append(w.z.ToString("0.0", CultureInfo.InvariantCulture));
            }
            Debug.Log(sb.ToString());
        }
    }
}
