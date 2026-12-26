using System;
using UnityEngine;

namespace WorldTour.World.Bake22.Bench
{
    // The rules of each step with nothing drawn: positions are bench metres (x right, z away, origin at the middle of the work area).

    public sealed class MeasureModel
    {
        public const float PourSeconds = 3f, HoldAtLine = 0.7f, ScoopRepeat = 0.55f;
        public readonly bool Pour;
        public readonly int Unit, Target, Tool;   // all in 1/Unit
        public int Amount, Overshoots, Scoops, TakeBacks;
        float _pourCarry, _hold, _repeat;
        bool _waiting;
        /// <summary>POL35: the pour has stopped itself at the line.</summary>
        public bool Waiting { get { return _waiting; } }

        public MeasureModel(int targetNum, int targetDen, int toolNum, int toolDen, string unit)
        {
            Pour = unit == "g" || unit == "ml";
            targetDen = Mathf.Max(1, targetDen); toolDen = Mathf.Max(1, toolDen);
            Unit = Frac.Lcm(targetDen, toolDen);
            Target = Mathf.Max(1, targetNum * (Unit / targetDen));
            Tool = Mathf.Max(1, toolNum * (Unit / toolDen));
        }

        /// <summary>The largest amount the bowl holds.</summary>
        public int Capacity { get { return Target + Mathf.Max(Tool * 2, Target / 2); } }
        public Frac Now { get { return new Frac(Amount, Unit); } }
        public Frac Goal { get { return new Frac(Target, Unit); } }
        public Frac ToolSize { get { return new Frac(Tool, Unit); } }
        /// <summary>At the line. A pour counts within 2 percent; scoops must be right unless the tool cannot reach the line exactly.</summary>
        public bool AtLine
        {
            get
            {
                if (Pour) return Mathf.Abs(Amount - Target) <= Target / 50;
                return Amount == Target || (Target % Tool != 0 && Mathf.Abs(Amount - Target) * 2 < Tool);
            }
        }
        public bool Over { get { return Amount > Target && !AtLine; } }

        /// <summary>One tool-full. False when the bowl cannot hold more.</summary>
        public bool Add()
        {
            if (Amount + Tool > Capacity) return false;
            bool was = Over;
            Amount += Tool; Scoops++;
            if (!was && Over) Overshoots++;
            return true;
        }

        public bool TakeBack()
        {
            if (Amount <= 0) return false;
            int step = Pour ? Mathf.Max(Tool, Target / 10) : Tool;
            // a poured amount lands on the line when the line is within this step
            int next = Amount - step;
            if (Pour && Amount > Target && next < Target) next = Target;
            Amount = Mathf.Max(0, next); TakeBacks++; _pourCarry = 0f;
            return true;
        }

        /// <summary>Holding the source. Returns true when the amount changed this frame.</summary>
        public bool Hold(bool pressed, float dt)
        {
            if (pressed) { _repeat = 0f; _hold = 0f; _waiting = false; _pourCarry = 0f; if (!Pour) return Add(); }
            if (!Pour)
            {
                _repeat += dt;
                if (_repeat < ScoopRepeat || AtLine) return false;   // holding repeats, but stops at the line
                _repeat = 0f;
                return Add();
            }
            if (_waiting) { _hold += dt; if (_hold < HoldAtLine) return false; _waiting = false; }
            _pourCarry += Target / PourSeconds * Mathf.Min(dt, 0.1f);
            int n = (int)(_pourCarry / Tool) * Tool;
            if (n <= 0) return false;
            _pourCarry -= n;
            bool below = Amount < Target;
            if (below && Amount + n >= Target) { Amount = Target; _waiting = true; _hold = 0f; _pourCarry = 0f; return true; }   // it stops itself at the line
            if (Amount + n > Capacity) return false;
            bool was = Over;
            Amount += n;
            if (!was && Over) Overshoots++;
            return true;
        }
    }

    public sealed class KneadModel
    {
        public const float Need = 4.5f, TapWorth = 0.18f, Reach = 0.55f;
        public float Done;
        public Vector2 Stretch = Vector2.right;
        public float Squash;       // 0..1, how squashed right now
        public int Strokes;
        Vector2 _dir;
        bool _on;

        public float Smooth { get { return Mathf.Clamp01(Done / Need); } }
        public bool Complete { get { return Done >= Need - 0.0001f; } }

        /// <summary>Returns true when a new push or pull began (for a sound and a puff).</summary>
        public bool Feed(Gesture g, Grip grip)
        {
            bool stroke = false;
            if (grip == Grip.Began) { _on = g.Start.magnitude <= Reach; _dir = Vector2.zero; if (_on) { Squash = 0.5f; } }
            else if (grip == Grip.Held && _on)
            {
                Vector2 d = g.Delta;
                if (d.magnitude > 0.004f)
                {
                    Done += d.magnitude; Stretch = d.normalized;
                    Squash = Mathf.Min(1f, Squash + d.magnitude * 2.5f);
                    if (_dir == Vector2.zero || Vector2.Dot(_dir, Stretch) < -0.2f) { _dir = Stretch; Strokes++; stroke = true; }
                }
            }
            else if (grip == Grip.Ended && _on && g.IsTap) { Done += TapWorth; Squash = 1f; stroke = true; }
            if (grip == Grip.Ended || grip == Grip.Cancelled) _on = false;
            return stroke;
        }
        public bool Holding { get { return _on; } }
    }

    /// <summary>Letter folds: left third over, then right third over; the layers triple.</summary>
    public sealed class FoldModel
    {
        public const float Commit = 0.35f;
        public readonly int Folds;
        public readonly float Width;
        public int Made, Side, Layers = 1, Misses;
        public float Turn;   // 0..1 of the flap being folded now
        bool _on;

        public FoldModel(int folds, float width) { Folds = Mathf.Clamp(folds, 1, 6); Width = width; }
        public bool Complete { get { return Made >= Folds; } }
        /// <summary>+1 when the left flap goes right, -1 when the right flap goes left.</summary>
        public float Direction { get { return Side == 0 ? 1f : -1f; } }
        public bool Holding { get { return _on; } }

        /// <summary>Returns true when a flap landed.</summary>
        public bool Feed(Gesture g, Grip grip)
        {
            if (Complete) return false;
            if (grip == Grip.Began)
            {
                // anywhere on the flap's half of the sheet, and a margin round it
                _on = g.Start.x * Direction < Width * 0.12f && Mathf.Abs(g.Start.x) < Width * 0.75f && Mathf.Abs(g.Start.y) < 0.5f;
                Turn = 0f;
            }
            else if (grip == Grip.Held && _on) Turn = Mathf.Clamp01((g.Last.x - g.Start.x) * Direction / (Width * 0.6f));
            else if (grip == Grip.Ended && _on)
            {
                _on = false;
                float t = Mathf.Clamp01((g.Last.x - g.Start.x) * Direction / (Width * 0.6f));
                // a sloppy drag that got far enough counts; after two misses a plain tap folds it
                if (t >= Commit || (g.IsTap && Misses >= 2)) { Land(); return true; }
                Misses++; Turn = 0f;
            }
            else if (grip == Grip.Cancelled) { _on = false; Turn = 0f; }
            return false;
        }

        void Land()
        {
            Turn = 0f;
            if (Side == 0) { Side = 1; return; }
            Side = 0; Made++; Layers *= 3;
        }
    }

    public sealed class CutModel
    {
        public readonly int Pieces;
        public readonly float Width, Depth;
        public readonly float[] Cuts;   // sorted, 0..1
        public int Count, Lines, TakeBacks;
        readonly float[] _sizes;

        public CutModel(int pieces, float width, float depth)
        {
            Pieces = Mathf.Clamp(pieces, 2, 12); Width = width; Depth = depth;
            Cuts = new float[Pieces - 1]; _sizes = new float[Pieces];
        }

        public bool Complete { get { return Count == Pieces - 1; } }
        public float[] Sizes() { CutMath.Sizes(Cuts, Count, _sizes); return _sizes; }
        public float Worst() { return CutMath.WorstError(Sizes(), Pieces); }

        /// <summary>A finished gesture: a line cuts, a tap on a cut takes it back. +1 cut, -1 taken back, 0 nothing.</summary>
        public int Release(Gesture g)
        {
            if (g.IsTap)
            {
                float u = g.Start.x / Width + 0.5f;
                int best = -1; float bd = CutMath.TakeBackShare / Pieces;
                for (int i = 0; i < Count; i++) { float d = Mathf.Abs(Cuts[i] - u); if (d <= bd) { bd = d; best = i; } }
                if (best < 0 || Mathf.Abs(g.Start.y) > Depth) return 0;
                Remove(best); return -1;
            }
            float c = CutMath.Across(g.Start, g.Last, Width, Depth);
            if (c < 0f || Complete) return 0;
            c = CutMath.Snap(c, Pieces);
            for (int i = 0; i < Count; i++) if (Mathf.Abs(Cuts[i] - c) < 0.25f / Pieces) return 0;   // the same cut again
            int at = 0; while (at < Count && Cuts[at] < c) at++;
            for (int i = Count; i > at; i--) Cuts[i] = Cuts[i - 1];
            Cuts[at] = c; Count++; Lines++;
            return 1;
        }

        public bool Undo() { if (Count == 0) return false; Remove(Count - 1); return true; }
        void Remove(int at) { for (int i = at; i < Count - 1; i++) Cuts[i] = Cuts[i + 1]; Count--; TakeBacks++; }
    }

    /// <summary>Rolling pieces (or pressing a tart shell), then slashing baguettes.</summary>
    public sealed class ShapeModel
    {
        public const float RollNeed = 0.45f, PressTap = 0.17f, PressDrag = 0.9f, SlashLeast = 0.08f;
        public const int SlashesEach = 3;
        public readonly bool Press, Slashed;
        public readonly int Pieces;
        public readonly float[] Rolled;
        public readonly int[] Slashes;
        public readonly BenchLook Look = new BenchLook();
        public readonly Vector2[] At;
        public readonly float HalfW, HalfD;
        public int Active = -1;
        public int Presses;

        public ShapeModel(string recipeId, int pieces)
        {
            string r = recipeId == null ? "" : recipeId.ToLowerInvariant();
            Press = r.Contains("tart");
            Slashed = r.Contains("baguette");
            Pieces = Press ? 1 : Mathf.Clamp(pieces, 1, 8);
            Rolled = new float[Pieces]; Slashes = new int[Pieces]; At = new Vector2[Pieces];
            int perRow = Pieces <= 4 ? Pieces : (Pieces + 1) / 2, rows = Pieces <= 4 ? 1 : 2;
            float pitch = Mathf.Min(0.4f, 1.5f / perRow);
            for (int i = 0; i < Pieces; i++)
            {
                int row = i / perRow, inRow = row == rows - 1 ? Pieces - perRow * row : perRow;
                At[i] = new Vector2((i % perRow - (inRow - 1) * 0.5f) * pitch, rows == 1 ? 0f : (row == 0 ? 0.2f : -0.2f));
            }
            HalfW = Press ? 0.32f : pitch * 0.42f;
            HalfD = Press ? 0.32f : rows == 1 ? 0.26f : 0.17f;
        }

        public bool AllRolled { get { for (int i = 0; i < Pieces; i++) if (Rolled[i] < 1f) return false; return true; } }
        public bool Complete
        {
            get
            {
                if (!AllRolled) return false;
                if (Slashed) for (int i = 0; i < Pieces; i++) if (Slashes[i] < SlashesEach) return false;
                return true;
            }
        }

        public int Nearest(Vector2 p)
        {
            int best = -1; float bd = 1.3f;
            for (int i = 0; i < Pieces; i++)
            {
                float d = Mathf.Max(Mathf.Abs(p.x - At[i].x) / (HalfW * 1.2f), Mathf.Abs(p.y - At[i].y) / (HalfD * 1.5f));
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        /// <summary>The mark's turn from "straight across the loaf", from the drag's compass angle (0 = away from her).</summary>
        public static float SlashYaw(float dragDegrees)
        {
            float a = dragDegrees - 90f;
            while (a > 90f) a -= 180f;
            while (a < -90f) a += 180f;
            return Mathf.Clamp(a, -80f, 80f);
        }

        /// <summary>What happened: 0 nothing, 1 rolled a bit more, 2 a piece finished, 3 a slash made.</summary>
        public int Feed(Gesture g, Grip grip)
        {
            if (grip == Grip.Began) { Active = Nearest(g.Start); return 0; }
            int i = Active;
            if (grip == Grip.Cancelled) { Active = -1; return 0; }
            if (i < 0 || grip == Grip.None) return 0;
            int what = 0;
            if (grip == Grip.Held || grip == Grip.Ended)
            {
                if (Rolled[i] < 1f)
                {
                    float add = Press ? g.Delta.magnitude / PressDrag : Mathf.Abs(g.Delta.y) / RollNeed;
                    if (grip == Grip.Ended && g.IsTap) { add = Press ? PressTap : 0.12f; Presses++; }
                    if (add > 0.0005f)
                    {
                        Rolled[i] = Mathf.Min(1f, Rolled[i] + add); what = 1;
                        if (Rolled[i] > 0.97f) { Rolled[i] = 1f; what = 2; Active = -1; return what; }   // the rest of this drag is not a slash
                    }
                }
                else if (grip == Grip.Ended && Slashed && Slashes[i] < SlashesEach)
                {
                    Vector2 d = g.Last - g.Start;
                    if (d.magnitude >= SlashLeast)
                    {
                        if (i == 0)
                        {
                            float u = Mathf.Clamp(((g.Start.x + g.Last.x) * 0.5f - At[0].x) / HalfW, -0.8f, 0.8f);
                            // on the bench the loaves lie away from her, so "along the loaf" is z
                            float along = Mathf.Clamp(((g.Start.y + g.Last.y) * 0.5f - At[0].y) / HalfD, -0.85f, 0.85f);
                            float deg = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
                            Look.AddSlash(along, SlashYaw(deg));
                        }
                        Slashes[i]++; what = 3;
                    }
                }
            }
            if (grip == Grip.Ended) Active = -1;
            return what;
        }
    }

    public sealed class BakeModel
    {
        public const float Deep = 1.5f, TooPale = 0.8f, DarkFrom = 1.15f;
        public readonly float BakeSeconds, GoldenSeconds;
        public readonly bool Calm;
        public float Seconds, Level;
        public bool InOven = true;
        public int TimesOut;

        public BakeModel(float bakeSeconds, float goldenSeconds, bool calm)
        {
            BakeSeconds = Mathf.Max(1f, bakeSeconds); GoldenSeconds = Mathf.Max(1f, goldenSeconds); Calm = calm;
        }

        public static float LevelAt(float seconds, float bake, float golden, bool calm)
        {
            if (seconds <= bake) return Mathf.Clamp01(seconds / bake);
            if (calm || seconds <= bake + golden) return 1f;   // calm mode waits at golden
            return Mathf.Min(Deep, 1f + (seconds - bake - golden) / golden * 0.5f);
        }

        public void Tick(float dt)
        {
            if (!InOven) return;
            Seconds += Mathf.Min(dt, 0.25f);   // a long stall (a tab in the background) must not burn it
            Level = Mathf.Max(Level, LevelAt(Seconds, BakeSeconds, GoldenSeconds, Calm));
        }

        public void TakeOut() { if (InOven) { InOven = false; TimesOut++; } }
        public void BackIn() { InOven = true; }
        public bool Pale { get { return Level < TooPale; } }
        public bool Dark { get { return Level > DarkFrom; } }
    }

    public sealed class DecorateModel
    {
        public const float Margin = 1.25f, OffAt = 1.35f, PickRadius = 0.07f;
        public readonly BenchLook Look;
        public readonly float HalfW, HalfD;
        public readonly int Least;
        public char Selected;
        public int Changes;
        /// <summary>Toppings put on by an earlier step: they stay, so the saved looks add up (rules' BakeLook.Merge).</summary>
        public readonly int Locked;
        public const float DabGap = 0.07f;
        readonly System.Collections.Generic.List<string> _undo = new System.Collections.Generic.List<string>(32);

        public DecorateModel(string startLook, float halfW, float halfD, int least, char selected)
        {
            Look = BenchLook.Decode(startLook);
            HalfW = Mathf.Max(0.01f, halfW); HalfD = Mathf.Max(0.01f, halfD);
            Locked = Look.Toppings.Count;
            Least = Mathf.Max(0, least); Selected = BenchLook.KindIndex(selected) >= 0 ? selected : 'c';
        }

        public int Mine { get { return Look.Toppings.Count - Locked; } }
        public bool CanFinish { get { return Mine >= Mathf.Min(Least, BenchLook.MaxToppings - Locked); } }
        /// <summary>Cream, glaze, chocolate and sugar spread along a drag; fruit and leaves are placed one by one.</summary>
        public static bool Spreads(char kind) { return kind == 'c' || kind == 'g' || kind == 'k' || kind == 'p'; }
        Vector2 _lastDab;
        bool _stroke;

        /// <summary>One more dab of a spreading stroke. The whole stroke is one undo.</summary>
        public bool Spread(char kind, Vector2 p)
        {
            if (!OnPastry(p) || Look.Toppings.Count >= BenchLook.MaxToppings) return false;
            if (_stroke && Vector2.Distance(p, _lastDab) < DabGap) return false;
            if (!_stroke) { Remember(); _stroke = true; }
            _lastDab = p;
            return Look.AddTopping(kind, p.x / HalfW, p.y / HalfD);
        }
        public bool Stroking { get { return _stroke; } }
        public void EndStroke() { _stroke = false; }
        public bool CanUndo { get { return _undo.Count > 0; } }
        /// <summary>p is bench metres from the pastry's middle.</summary>
        public bool OnPastry(Vector2 p) { return Mathf.Abs(p.x) <= HalfW * Margin && Mathf.Abs(p.y) <= HalfD * Margin; }
        public bool OffPastry(Vector2 p) { return Mathf.Abs(p.x) > HalfW * OffAt || Mathf.Abs(p.y) > HalfD * OffAt; }

        void Remember() { if (_undo.Count >= 40) _undo.RemoveAt(0); _undo.Add(Look.Encode()); Changes++; }

        public bool Place(char kind, Vector2 p)
        {
            if (!OnPastry(p) || Look.Toppings.Count >= BenchLook.MaxToppings || BenchLook.KindIndex(kind) < 0) return false;
            Remember();
            return Look.AddTopping(kind, p.x / HalfW, p.y / HalfD);
        }

        /// <summary>The topmost topping under p, or -1.</summary>
        public int Pick(Vector2 p)
        {
            int best = -1; float bd = PickRadius;
            for (int i = Look.Toppings.Count - 1; i >= Locked; i--)
            {
                var t = Look.Toppings[i];
                float d = Vector2.Distance(p, new Vector2(t.U * HalfW, t.V * HalfD));
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        /// <summary>Drop a picked topping: off the pastry removes it, elsewhere moves it.</summary>
        public void Drop(int index, Vector2 p)
        {
            if (index < Locked || index >= Look.Toppings.Count) return;
            Remember();
            var t = Look.Toppings[index];
            Look.Toppings.RemoveAt(index);
            if (!OffPastry(p)) Look.AddTopping(t.Kind, p.x / HalfW, p.y / HalfD);
        }

        public bool Undo()
        {
            if (_undo.Count == 0) return false;
            var back = BenchLook.Decode(_undo[_undo.Count - 1]);
            _undo.RemoveAt(_undo.Count - 1);
            Look.Toppings.Clear(); Look.Toppings.AddRange(back.Toppings);
            Changes++;
            return true;
        }
    }
}
