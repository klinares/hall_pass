using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// 12.5 part 3 (EPROMPT): the one E key. Every source that E can act on (a sticker, a dog, a crew member, a townsperson, a desk, a gate, a gremlin ...) offers its
    /// nearest target in reach each frame (<see cref="Offer"/>: distance, a short verb, a screen anchor, whether it starts a battle). The winner of the LAST COMPLETED frame
    /// is the only source that acts on an E press and the only one that draws "E: verb"; so nothing depends on Update order. A battle (a gremlin) never wins a tie: it
    /// loses to anything not a battle within <see cref="BattleGap"/> metres of its own distance, so E never starts a fight by accident. Plain C#, tested in edit mode.
    /// </summary>
    public sealed class EArbiter
    {
        public const float BattleGap = 0.5f;

        public struct Entry
        {
            public string Id, Verb;
            public float Dist;
            public Vector2 Anchor;
            public bool Battle;
        }

        readonly List<Entry> _cur = new List<Entry>(), _prev = new List<Entry>();
        int _curFrame = int.MinValue / 2, _prevFrame = int.MinValue / 2;
        string _lastLogged = "";

        /// <summary>Set by the game in test mode: called when the winner of a completed frame differs from the one before (id and verb, "" when none).</summary>
        public System.Action<string> WinnerChanged;

        void Roll(int frame)
        {
            if (frame == _curFrame) return;
            _prev.Clear(); _prev.AddRange(_cur); _prevFrame = _curFrame;
            _cur.Clear(); _curFrame = frame;
            if (WinnerChanged != null)
            {
                int w = Pick(_prev, _prevFrame == frame - 1);
                string now = w >= 0 ? _prev[w].Id + "|" + _prev[w].Verb + "|" + _prev[w].Dist.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : "";
                string key = w >= 0 ? _prev[w].Id + "|" + _prev[w].Verb : "";
                if (key != _lastLogged) { _lastLogged = key; WinnerChanged(now); }
            }
        }

        /// <summary>One source's nearest target in reach this frame. A source offers at most once a frame (a second offer from the same id replaces the first when nearer).</summary>
        public void Offer(int frame, string id, float dist, string verb, Vector2 anchor, bool battle)
        {
            Roll(frame);
            for (int i = 0; i < _cur.Count; i++)
                if (_cur[i].Id == id)
                {
                    if (dist < _cur[i].Dist) _cur[i] = new Entry { Id = id, Dist = dist, Verb = verb, Anchor = anchor, Battle = battle };
                    return;
                }
            _cur.Add(new Entry { Id = id, Dist = dist, Verb = verb, Anchor = anchor, Battle = battle });
        }

        /// <summary>The offers of the frame before <paramref name="frame"/> (the completed one).</summary>
        List<Entry> Completed(int frame, out bool ok)
        {
            if (_curFrame == frame - 1) { ok = true; return _cur; }
            if (_curFrame == frame && _prevFrame == frame - 1) { ok = true; return _prev; }
            ok = false; return _prev;
        }

        static float Key(Entry e) { return e.Dist + (e.Battle ? BattleGap : 0f); }

        /// <summary>The index of the winner in a list: the least distance, a battle counting BattleGap further; on an exact tie a plain target beats a battle, then the id decides.</summary>
        static int Pick(List<Entry> list, bool ok)
        {
            if (!ok || list.Count == 0) return -1;
            int best = 0;
            for (int i = 1; i < list.Count; i++)
            {
                float a = Key(list[i]), b = Key(list[best]);
                if (a < b - 1e-5f || (Mathf.Abs(a - b) <= 1e-5f && Better(list[i], list[best]))) best = i;
            }
            return best;
        }

        static bool Better(Entry x, Entry y)
        {
            if (x.Battle != y.Battle) return !x.Battle;
            return string.CompareOrdinal(x.Id, y.Id) < 0;
        }

        /// <summary>The winning offer of the completed frame before <paramref name="frame"/>, or false when none.</summary>
        public bool Winner(int frame, out Entry e)
        {
            bool ok; List<Entry> l = Completed(frame, out ok);
            int w = Pick(l, ok);
            if (w < 0) { e = default(Entry); return false; }
            e = l[w]; return true;
        }

        public bool Wins(int frame, string id)
        {
            Entry e;
            return Winner(frame, out e) && e.Id == id;
        }

        /// <summary>The "E: verb" text when <paramref name="id"/> is the winner, else <paramref name="plain"/> (the plain name tag, with no "press E").</summary>
        public string Text(int frame, string id, string plain)
        {
            Entry e;
            return Winner(frame, out e) && e.Id == id ? "E: " + e.Verb : plain;
        }

        /// <summary>True when some other source (not a battle) offers a target within BattleGap of <paramref name="dist"/>: a gremlin's automatic start waits for it. Looks at this frame's and the last frame's offers.</summary>
        public bool OtherWithin(int frame, string id, float dist)
        {
            bool ok; List<Entry> l = Completed(frame, out ok);
            if (ok) foreach (Entry e in l) if (e.Id != id && !e.Battle && e.Dist <= dist + BattleGap) return true;
            if (_curFrame == frame) foreach (Entry e in _cur) if (e.Id != id && !e.Battle && e.Dist <= dist + BattleGap) return true;
            return false;
        }

        public void Clear() { _cur.Clear(); _prev.Clear(); _curFrame = _prevFrame = int.MinValue / 2; _lastLogged = ""; }
    }
}
