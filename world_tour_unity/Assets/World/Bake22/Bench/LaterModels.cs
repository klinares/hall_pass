using UnityEngine;

namespace WorldTour.World.Bake22.Bench
{
    // BAKES31: the rules of the new steps with nothing drawn. Positions are bench metres (x right, z away, origin at the middle of the work area).

    /// <summary>Drag the spoon round the bowl. Turns count; straight drags and taps count a little, so it can never stick.</summary>
    public sealed class StirModel
    {
        public const float Need = 4.5f, Reach = 0.55f, Dead = 0.035f, TapWorth = 0.25f, TravelWorth = 0.2f;
        public float Done, Angle;   // Done in turns, Angle in degrees (for the swirl)
        Vector2 _last;
        bool _on;
        int _halves;

        public bool Holding { get { return _on; } }
        public float Smooth { get { return Mathf.Clamp01(Done / Need); } }
        public bool Complete { get { return Done >= Need - 0.0001f; } }

        /// <summary>True each half turn (for a sound).</summary>
        public bool Feed(Gesture g, Grip grip)
        {
            if (grip == Grip.Began) { _on = g.Start.magnitude <= Reach; _last = g.Start; }
            else if (grip == Grip.Held && _on)
            {
                Vector2 now = g.Last;
                if (g.Delta.magnitude > 0.004f)
                {
                    if (now.magnitude > Dead && _last.magnitude > Dead)
                    {
                        float a = Mathf.Clamp(Vector2.SignedAngle(_last, now), -60f, 60f);
                        Angle += a; Done += Mathf.Abs(a) / 360f;
                    }
                    Done += g.Delta.magnitude * TravelWorth;
                }
                _last = now;
            }
            else if (grip == Grip.Ended && _on && g.IsTap) { Done += TapWorth; Angle += 40f; }
            if (grip == Grip.Ended || grip == Grip.Cancelled) _on = false;
            int h = (int)(Done * 2f);
            if (h == _halves) return false;
            _halves = h; return true;
        }
    }

    /// <summary>Where the long eclairs lie: one lane each, side by side, running away from her. Shared by piping and spreading.</summary>
    public static class Lanes
    {
        public const float Standard = 0.36f;
        public static float Pitch(int n) { return Mathf.Min(0.3f, 1.36f / Mathf.Max(1, n)); }
        public static float X(int i, int n) { return (i - (n - 1) * 0.5f) * Pitch(n); }
        public static int Nearest(Vector2 p, int n)
        {
            if (Mathf.Abs(p.y) > 0.45f) return -1;
            int i = Mathf.RoundToInt(p.x / Pitch(n) + (n - 1) * 0.5f);
            if (i < -1 || i > n) return -1;
            i = Mathf.Clamp(i, 0, n - 1);
            return Mathf.Abs(p.x - X(i, n)) <= Pitch(n) * 0.75f ? i : -1;
        }
    }

    /// <summary>Drag to pipe each long eclair. Judged on how alike the lengths are, as the cut pieces are.</summary>
    public sealed class PipeModel
    {
        public const float Least = 0.1f, Most = 0.56f, Reach = 0.3f;
        public const int TapsBeforeHelp = 2;
        public readonly int Pieces;
        public readonly float[] Length, Middle;   // 0 length = not piped yet
        public int Misses, TakeBacks;
        readonly int[] _order;
        int _count;

        public PipeModel(int pieces)
        {
            Pieces = Mathf.Clamp(pieces, 1, 8);
            Length = new float[Pieces]; Middle = new float[Pieces]; _order = new int[Pieces];
        }

        public int Count { get { return _count; } }
        public bool Complete { get { return _count == Pieces; } }

        /// <summary>A finished gesture. +1 a line was piped (or piped again), -1 taken back, 0 nothing.</summary>
        public int Release(Gesture g)
        {
            int i = Lanes.Nearest(g.Start, Pieces);
            if (i < 0) return 0;
            float a = Mathf.Clamp(g.Start.y, -Reach, Reach), b = Mathf.Clamp(g.Last.y, -Reach, Reach), len = Mathf.Min(Most, Mathf.Abs(b - a));
            if (!g.IsTap && len >= Least) { Set(i, (a + b) * 0.5f, len); return 1; }
            if (Length[i] > 0f) { if (!g.IsTap) return 0; Remove(i); return -1; }
            // a tap or a very short drag: after two, it pipes one of the usual length, so she is never stuck
            if (Misses >= TapsBeforeHelp) { Set(i, 0f, Usual()); return 1; }
            Misses++;
            return 0;
        }

        /// <summary>The length of the ones already there, else the standard one.</summary>
        public float Usual()
        {
            float sum = 0f; int n = 0;
            for (int i = 0; i < Pieces; i++) if (Length[i] > 0f) { sum += Length[i]; n++; }
            return n == 0 ? Lanes.Standard : sum / n;
        }

        void Set(int i, float middle, float length)
        {
            if (Length[i] <= 0f) _order[_count++] = i;
            Length[i] = length; Middle[i] = middle;
        }

        void Remove(int i)
        {
            Length[i] = 0f; TakeBacks++;
            int k = 0;
            for (int j = 0; j < _count; j++) if (_order[j] != i) _order[k++] = _order[j];
            _count = k;
        }

        public bool Undo() { if (_count == 0) return false; Remove(_order[_count - 1]); return true; }

        /// <summary>The worst line's difference from the average, as a share of the average.</summary>
        public float Worst()
        {
            float mean = Usual(), worst = 0f;
            for (int i = 0; i < Pieces; i++) if (Length[i] > 0f) worst = Mathf.Max(worst, Mathf.Abs(Length[i] - mean) / mean);
            return worst;
        }
    }

    /// <summary>Places to fill, one press each: macaron rounds and madeleine shells (two rows of four). A drag across them fills them too.</summary>
    public sealed class SpotsModel
    {
        public const float Reach = 0.135f;
        public const int MissesBeforeHelp = 2;
        public readonly Vector2[] At;
        public readonly bool[] Filled;
        public int Count, Misses;
        bool _gave;   // this gesture has filled a place already, so its release is not a miss

        public SpotsModel(bool macaron)
        {
            At = new Vector2[8]; Filled = new bool[8];
            for (int i = 0; i < 8; i++)
            {
                int c = i % 4;
                // the macarons' rounds stand in pairs: two make one
                float x = macaron ? (c - 1.5f) * 0.25f + (c < 2 ? -0.09f : 0.09f) : (c - 1.5f) * 0.3f;
                At[i] = new Vector2(x, i < 4 ? 0.17f : -0.13f);
            }
        }

        public bool Complete { get { return Count == At.Length; } }
        public int Next() { for (int i = 0; i < At.Length; i++) if (!Filled[i]) return i; return -1; }

        int Near(Vector2 p)
        {
            int best = -1; float bd = Reach;
            for (int i = 0; i < At.Length; i++) { float d = Vector2.Distance(p, At[i]); if (!Filled[i] && d <= bd) { bd = d; best = i; } }
            return best;
        }

        /// <summary>The place that was filled by this moment of the gesture, or -1.</summary>
        public int Feed(Gesture g, Grip grip)
        {
            if (grip != Grip.Began && grip != Grip.Held && grip != Grip.Ended) return -1;
            if (grip == Grip.Began) _gave = false;
            int i = Near(grip == Grip.Began ? g.Start : g.Last);
            if (i < 0 && grip == Grip.Ended && g.IsTap && !_gave && Mathf.Abs(g.Start.x) < 0.75f && Mathf.Abs(g.Start.y) < 0.45f)
            {
                // a tap on a full place or between them: after two, the next empty one is filled
                if (Misses >= MissesBeforeHelp) i = Next(); else Misses++;
            }
            if (i >= 0) { Filled[i] = true; Count++; _gave = true; }
            return i;
        }
    }

    /// <summary>Fill each shell, then give it its top: one press each.</summary>
    public sealed class SandwichModel
    {
        public const int Pieces = 4;
        public const float Pitch = 0.36f;
        public readonly int[] State = new int[Pieces];   // 0 bare, 1 filled, 2 topped
        int _touched = -1;

        public static float X(int i) { return (i - (Pieces - 1) * 0.5f) * Pitch; }
        public bool Complete { get { for (int i = 0; i < Pieces; i++) if (State[i] < 2) return false; return true; } }
        public int Next() { for (int i = 0; i < Pieces; i++) if (State[i] < 2) return i; return -1; }

        static int Near(Vector2 p)
        {
            if (Mathf.Abs(p.y) > 0.45f) return -1;
            for (int i = 0; i < Pieces; i++) if (Mathf.Abs(p.x - X(i)) <= Pitch * 0.5f) return i;
            return -1;
        }

        /// <summary>The macaron that moved on one stage, or -1. One stage per press and per macaron a drag passes over.</summary>
        public int Feed(Gesture g, Grip grip)
        {
            if (grip == Grip.Cancelled) { _touched = -1; return -1; }
            if (grip != Grip.Began && grip != Grip.Held) { if (grip == Grip.Ended) _touched = -1; return -1; }
            int i = Near(grip == Grip.Began ? g.Start : g.Last);
            if (grip == Grip.Began) _touched = -1;
            if (i < 0 || i == _touched) return -1;
            _touched = i;
            if (State[i] >= 2) return -1;
            State[i]++;
            return i;
        }
    }

    /// <summary>Drag along each eclair to spread the chocolate from end to end. Positions along it: 0 the near end, 1 the far end.</summary>
    public sealed class SpreadModel
    {
        public const float Enough = 0.72f, TapWidth = 0.4f;
        public readonly int Pieces;
        public readonly float[] Lo, Hi;
        public SpreadModel(int pieces)
        {
            Pieces = Mathf.Clamp(pieces, 1, 8);
            Lo = new float[Pieces]; Hi = new float[Pieces];
            for (int i = 0; i < Pieces; i++) { Lo[i] = 1f; Hi[i] = 0f; }
        }
        public float Covered(int i) { return Mathf.Max(0f, Hi[i] - Lo[i]); }
        public bool Done(int i) { return Covered(i) >= 1f; }
        public bool Complete { get { for (int i = 0; i < Pieces; i++) if (!Done(i)) return false; return true; } }
        public int Next() { for (int i = 0; i < Pieces; i++) if (!Done(i)) return i; return -1; }

        /// <summary>The eclair whose chocolate grew, or -1.</summary>
        public int Feed(Gesture g, Grip grip)
        {
            if (grip != Grip.Held && grip != Grip.Ended) return -1;
            Vector2 p = g.Last;
            int i = Lanes.Nearest(p, Pieces);
            if (i < 0 || Done(i)) return -1;
            float u = Mathf.Clamp01(p.y / Lanes.Standard + 0.5f), was = Covered(i);
            if (g.IsTap)
            {
                if (grip != Grip.Ended) return -1;
                // each tap adds a stretch: three taps cover one, wherever they are
                float want = Mathf.Min(1f, was + TapWidth);
                float mid = was > 0f ? (Lo[i] + Hi[i]) * 0.5f : u;
                Lo[i] = Mathf.Clamp(mid - want * 0.5f, 0f, 1f - want); Hi[i] = Lo[i] + want;
            }
            else
            {
                float from = Mathf.Clamp01((p.y - g.Delta.y) / Lanes.Standard + 0.5f);
                Lo[i] = Mathf.Min(Lo[i], Mathf.Min(u, from)); Hi[i] = Mathf.Max(Hi[i], Mathf.Max(u, from));
            }
            if (Covered(i) >= Enough) { Lo[i] = 0f; Hi[i] = 1f; }
            return Covered(i) > was ? i : -1;
        }
    }
}
