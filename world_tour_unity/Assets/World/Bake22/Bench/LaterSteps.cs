using UnityEngine;
using UnityEngine.UI;

namespace WorldTour.World.Bake22.Bench
{
    /// <summary>
    /// BAKES31: the hand steps of the later bakes. The recipe's line id says which one (the contract's StepKind stays as it is: stirring is a kneading,
    /// piping and filling shells are shapings, chocolate, filling and sugar are decorations). Null: the usual step of that kind.
    /// </summary>
    public static class LaterSteps
    {
        public static IBakeStep Make(StepSpec s)
        {
            if (s == null || !BenchFactory.On) return null;
            switch (s.LineId)
            {
                case "step.stir": return new StirStep();
                case "step.shape.eclair": return new PipeStep();
                case "step.shape.macaron": return new SpotsStep(true);
                case "step.shape.madeleine": return new SpotsStep(false);
                case "step.deco.filling": return new SandwichStep();
                case "step.deco.chocolate": return new SpreadStep();
                case "step.deco.sugar": return new SugarStep();
                default: return null;
            }
        }

        /// <summary>The eclairs she piped, for spreading them afterwards (their number and lengths).</summary>
        public static float[] Piped;

        internal static float BakedOf(BenchLook l) { return l.Bake < 0 ? 1f : l.Bake / 100f; }
        internal static string Plain(int bake) { return new BenchLook { Bake = bake }.Encode(); }
    }

    public sealed class StirStep : BenchStep
    {
        public StirModel Model { get; private set; }
        const float BatterY = 0.075f;
        Transform _batter, _spoon;
        readonly Transform[] _lumps = new Transform[6];
        Image _bar;
        Vector2 _at;

        public override string Probe() { return base.Probe() + " step=stir" + (Model != null ? " turns=" + Mathf.RoundToInt(Model.Done * 100f) : ""); }

        protected override void Build()
        {
            Model = new StirModel();
            Plane = 0.12f; _at = new Vector2(0.22f, -0.04f);
            var place = Rig.Place;
            string id = Spec.RecipeId ?? "";
            Rig.Part("Bowl", Rig.Tool("bowl"), place.paper, Vector3.zero, new Vector3(0.76f, 0.17f, 0.76f));
            _batter = Rig.Part("Batter", Rig.Tool("batter_" + id), place.dough, new Vector3(0f, BatterY, 0f), new Vector3(0.55f, 0.045f, 0.55f));
            for (int i = 0; i < _lumps.Length; i++)
            {
                float a = i * 2.4f, r = 0.06f + 0.028f * i;
                _lumps[i] = Rig.Part("Lump", Rig.Tool("lump"), place.flour, new Vector3(Mathf.Cos(a) * r, BatterY + 0.03f, Mathf.Sin(a) * r), new Vector3(0.085f, 0.035f, 0.075f));
            }
            _spoon = Rig.Part("Spoon", Rig.Tool("spoon"), place.wood, new Vector3(_at.x, BatterY + 0.03f, _at.y), new Vector3(0.38f, 0.2f, 0.115f), null, true);
            // the finger holds the spoon by its bowl, which is at the mesh's left end
            var mesh = _spoon.GetChild(0);
            mesh.localPosition = new Vector3(0.1175f * mesh.localScale.x, mesh.localPosition.y, mesh.localPosition.z);
            var back = BenchRig.Image(Rig.Ui, "BarBack", null, BenchRig.Cream, new Vector2(0f, 60f), new Vector2(520f, 40f));
            _bar = BenchRig.Image(back.rectTransform, "Bar", null, BenchRig.Sage, new Vector2(-250f, 20f), new Vector2(0f, 24f));
            _bar.rectTransform.pivot = new Vector2(0f, 0.5f);
        }

        protected override void OnGesture(Grip grip)
        {
            if (Model.Feed(Gesture, grip)) { BenchSound.Knead(); Rig.Puff(Rig.BenchToUnits(_at.x, 0.14f, _at.y), 2); }
        }

        protected override void Animate(float dt, Vector2 units)
        {
            if (Model.Holding) _at = Vector2.ClampMagnitude(Gesture.Last, 0.24f);
            _spoon.localPosition = new Vector3(_at.x, BatterY + (Model.Holding ? 0.01f : 0.035f), _at.y);
            _spoon.localRotation = Quaternion.Euler(0f, -Mathf.Atan2(_at.y, _at.x) * Mathf.Rad2Deg, 0f);   // the handle points out over the rim
            _batter.localRotation = Quaternion.Euler(0f, -Model.Angle, 0f);
            float rough = 1f - Model.Smooth;
            for (int i = 0; i < _lumps.Length; i++)
            {
                float s = Mathf.Clamp01(rough * 1.6f - i * 0.09f);
                _lumps[i].gameObject.SetActive(s > 0.02f);
                _lumps[i].localScale = new Vector3(s, s, s);
            }
            var size = new Vector2(Mathf.Round(500f * Model.Smooth), 24f);
            if (_bar.rectTransform.sizeDelta != size) _bar.rectTransform.sizeDelta = size;
            if (Model.Complete) Finish(3);
        }

        protected override bool Next(out Vector2 from, out Vector2 to)
        {
            from = Rig.BenchToUnits(0.18f, Plane, 0f); to = Rig.BenchToUnits(-0.1f, Plane, 0.15f);
            return true;
        }
    }

    /// <summary>Drag to pipe each long eclair; a tap on one takes it back.</summary>
    public sealed class PipeStep : BenchStep
    {
        public PipeModel Model { get; private set; }
        Transform[] _made, _marks;
        Transform _bag, _preview;
        Bounds _raw;
        BenchButton _undo, _ok;
        Vector2 _bagAt;

        public override string Probe() { return base.Probe() + " step=pipe" + (Model != null ? " piped=" + Model.Count : ""); }

        protected override void Build()
        {
            Model = new PipeModel(Spec.Count);
            Plane = 0.03f; _bagAt = new Vector2(0.78f, -0.1f);
            var place = Rig.Place;
            int n = Model.Pieces;
            _made = new Transform[n]; _marks = new Transform[n];
            Rig.Part("Tray", Rig.Tool("tray"), place.metal, Vector3.zero, new Vector3(1.5f, 0.012f, 0.64f));
            for (int i = 0; i < n; i++)
            {
                // where to start and stop, shown by the hint
                _marks[i] = Rig.Part("Mark", null, place.flour, new Vector3(Lanes.X(i, n), 0.014f, 0f), new Vector3(0.012f, 0.003f, Lanes.Standard));
                _marks[i].gameObject.SetActive(false);
            }
            // the line under the finger is the same soft batter shape that stays, not a block
            GameObject shown;
            _preview = Rig.Pastry(Spec.RecipeId, "", 0f, Rig.Root, out shown);
            _raw = BenchRig.LocalBounds(_preview, _preview);
            _preview.gameObject.SetActive(false);
            _bag = Rig.Part("Bag", Rig.Tool("piping_bag"), place.paper, new Vector3(_bagAt.x, 0.05f, _bagAt.y), new Vector3(0.32f, 0.14f, 0.14f), null, true);
            _bag.localRotation = Quaternion.Euler(0f, 90f, 0f);
            _undo = Rig.Button("undo", "", new Vector2(-220f, 70f), new Vector2(160f, 96f), BenchRig.Blue);
            Rig.UndoIcon(_undo);
            _ok = Rig.Button("done", Rig.Line("btn.done"), new Vector2(220f, 70f), new Vector2(220f, 96f), BenchRig.Sage);
            Refresh();
        }

        void Refresh() { _ok.Enable(Model.Complete); _undo.Enable(Model.Count > 0); }

        void Lay(int i)
        {
            if (_made[i] != null) { BenchRig.Kill(_made[i].gameObject); _made[i] = null; }
            if (Model.Length[i] <= 0f) return;
            GameObject pastry;
            var h = Rig.Pastry(Spec.RecipeId, "", 0f, Rig.Root, out pastry);
            Place(h, BenchRig.LocalBounds(h, h), i, Model.Length[i], Model.Middle[i]);
            _made[i] = h;
        }

        void Place(Transform h, Bounds b, int i, float length, float middle)
        {
            float wide = Mathf.Min(0.11f, Lanes.Pitch(Model.Pieces) * 0.66f);
            float sz = wide / Mathf.Max(1e-4f, b.size.z);
            h.localScale = new Vector3(length / Mathf.Max(1e-4f, b.size.x), sz, sz);
            h.localRotation = Quaternion.Euler(0f, -90f, 0f);   // her lines run away from her
            h.localPosition = new Vector3(Lanes.X(i, Model.Pieces), 0.012f - b.min.y * sz, middle);
        }

        void LayAll(int what)
        {
            for (int i = 0; i < Model.Pieces; i++) Lay(i);
            if (what > 0) { BenchSound.Pop(); Rig.Puff(Rig.BenchToUnits(Gesture.Last.x, 0.08f, Gesture.Last.y), 3); } else BenchSound.Tap();
            Refresh();
            // not alike: the approved hint about length (this is not her asking, so it costs no star)
            if (Model.Complete && Model.Worst() > 0.12f) Rig.ShowHint(Spec.HintId); else Rig.HideHint();
        }

        protected override void OnGesture(Grip grip)
        {
            if (grip == Grip.Ended)
            {
                _preview.gameObject.SetActive(false);
                int what = Model.Release(Gesture);
                if (what != 0) { if (what < 0) FirstTry = false; LayAll(what); }
            }
            else if (grip == Grip.Cancelled) _preview.gameObject.SetActive(false);
        }

        protected override void OnButton(BenchButton b)
        {
            if (b == _undo) { if (Model.Undo()) { FirstTry = false; LayAll(-1); } }
            else if (b == _ok && Model.Complete)
            {
                LaterSteps.Piped = (float[])Model.Length.Clone();
                Finish(BenchStars.Cut(Model.Worst()));
            }
        }

        protected override void Animate(float dt, Vector2 units)
        {
            int lane = Gesture.Active ? Lanes.Nearest(Gesture.Start, Model.Pieces) : -1;
            bool drawing = lane >= 0 && !Gesture.IsTap;
            _preview.gameObject.SetActive(drawing);
            for (int i = 0; i < _made.Length; i++) if (_made[i] != null && !(drawing && i == lane) && !_made[i].gameObject.activeSelf) _made[i].gameObject.SetActive(true);
            if (drawing)
            {
                float a = Mathf.Clamp(Gesture.Start.y, -PipeModel.Reach, PipeModel.Reach), b = Mathf.Clamp(Gesture.Last.y, -PipeModel.Reach, PipeModel.Reach);
                Place(_preview, _raw, lane, Mathf.Max(0.02f, Mathf.Min(PipeModel.Most, Mathf.Abs(b - a))), (a + b) * 0.5f);
                if (_made[lane] != null) _made[lane].gameObject.SetActive(false);   // piping it again: the old line makes way
                _bagAt = new Vector2(Lanes.X(lane, Model.Pieces), b);
            }
            else if (!Gesture.Active) _bagAt = new Vector2(0.78f, -0.1f);
            // the nozzle (the bag's far end) is at the point
            _bag.localPosition = new Vector3(_bagAt.x, 0.05f, _bagAt.y + 0.15f);
        }

        protected override void OnHint() { for (int i = 0; i < _marks.Length; i++) _marks[i].gameObject.SetActive(true); }

        protected override bool Next(out Vector2 from, out Vector2 to)
        {
            if (Model.Complete) { from = to = _ok.At; return true; }
            int i = 0; while (i < Model.Pieces - 1 && Model.Length[i] > 0f) i++;
            float x = Lanes.X(i, Model.Pieces);
            from = Rig.BenchToUnits(x, Plane, -Lanes.Standard * 0.5f); to = Rig.BenchToUnits(x, Plane, Lanes.Standard * 0.5f);
            return true;
        }
    }

    /// <summary>One press a place: small rounds on the tray (macaron), batter in the shell moulds (madeleine).</summary>
    public sealed class SpotsStep : BenchStep
    {
        public SpotsModel Model { get; private set; }
        readonly bool _macaron;
        readonly Transform[] _made = new Transform[8];
        readonly float[] _grow = new float[8];
        Transform _bag;
        float _done;

        public SpotsStep(bool macaron) { _macaron = macaron; }

        public override string Probe() { return base.Probe() + " step=spots" + (Model != null ? " filled=" + Model.Count : ""); }

        protected override void Build()
        {
            Model = new SpotsModel(_macaron);
            Plane = 0.04f; _done = 0f;
            var place = Rig.Place;
            Rig.Part("Tray", Rig.Tool("tray"), place.metal, Vector3.zero, new Vector3(1.45f, 0.012f, 0.66f));
            for (int i = 0; i < Model.At.Length; i++)
            {
                Vector2 a = Model.At[i];
                _grow[i] = 0f; _made[i] = null;
                if (_macaron) Rig.Part("Ring", Rig.Tool("piping_ring"), place.paper, new Vector3(a.x, 0.012f, a.y), new Vector3(0.17f, 0.004f, 0.17f));
                else Rig.Part("Mould", Rig.Tool("mould"), place.metal, new Vector3(a.x, 0.012f, a.y), new Vector3(0.25f, 0.035f, 0.18f)).localRotation = Quaternion.Euler(0f, -90f, 0f);   // long side away from her
            }
            _bag = Rig.Part("Bag", Rig.Tool("piping_bag"), place.paper, new Vector3(0.78f, 0.05f, 0.05f), new Vector3(0.3f, 0.13f, 0.13f), null, true);
            _bag.localRotation = Quaternion.Euler(0f, 90f, 0f);
        }

        void Fill(int i)
        {
            Vector2 a = Model.At[i];
            if (_macaron) _made[i] = Rig.Part("Round", Rig.Tool("round_macaron"), Rig.Place.dough, new Vector3(a.x, 0.015f, a.y), new Vector3(0.16f, 0.045f, 0.16f));
            else
            {
                GameObject pastry;
                var h = Rig.Pastry(Spec.RecipeId, "", 0f, Rig.Root, out pastry);
                BenchRig.Fit(h, Vector3.zero, 0.2f, 0.14f);
                var turn = new GameObject("Turned").transform; turn.SetParent(Rig.Root, false);
                turn.localPosition = new Vector3(a.x, 0.028f, a.y); turn.localRotation = Quaternion.Euler(0f, -90f, 0f);   // the hinge toward her
                h.SetParent(turn, false);
                _made[i] = turn;
            }
            _grow[i] = Rig.Still ? 1f : 0.3f;
            _made[i].localScale = Vector3.one * _grow[i];
            _bag.localPosition = new Vector3(a.x, 0.09f, a.y + 0.14f);
            BenchSound.Pop();
            Rig.Puff(Rig.BenchToUnits(a.x, 0.08f, a.y), 3);
        }

        protected override void OnGesture(Grip grip) { int i = Model.Feed(Gesture, grip); if (i >= 0) Fill(i); }

        protected override void Animate(float dt, Vector2 units)
        {
            for (int i = 0; i < _made.Length; i++)
            {
                if (_made[i] == null || _grow[i] >= 1f) continue;
                _grow[i] = Mathf.Min(1f, _grow[i] + dt * 4f);
                _made[i].localScale = Vector3.one * _grow[i];
            }
            if (!Model.Complete) return;
            _done += dt;
            if (_done >= 0.7f) Finish(3);
        }

        protected override bool Next(out Vector2 from, out Vector2 to)
        {
            from = to = Vector2.zero;
            int i = Model.Next();
            if (i < 0) return false;
            from = to = Rig.BenchToUnits(Model.At[i].x, Plane, Model.At[i].y);
            return true;
        }
    }

    /// <summary>Press to put the filling on each shell, press again to add its top.</summary>
    public sealed class SandwichStep : BenchStep
    {
        public SandwichModel Model { get; private set; }
        readonly Transform[] _bottom = new Transform[SandwichModel.Pieces], _top = new Transform[SandwichModel.Pieces], _fill = new Transform[SandwichModel.Pieces];
        readonly float[] _drop = new float[SandwichModel.Pieces];
        const float Wait = 0.22f, Wide = 0.24f;
        float _done;
        int _bake;

        public override string Probe() { return base.Probe() + " step=sandwich" + (Model != null ? " left=" + Model.Next() : ""); }

        protected override void Build()
        {
            Model = new SandwichModel();
            Plane = 0.06f; _done = 0f;
            _bake = BakeSession.Look.Bake < 0 ? 100 : BakeSession.Look.Bake;
            Rig.Part("Board", null, Rig.Place.paper, new Vector3(0f, 0f, 0.07f), new Vector3(1.34f, 0.012f, 0.56f));
            for (int i = 0; i < SandwichModel.Pieces; i++)
            {
                float x = SandwichModel.X(i);
                _fill[i] = null; _drop[i] = 0f;
                _bottom[i] = Half("macaron_bottom", new Vector3(x, 0.012f, -0.02f));
                // the lower shell lies on its dome, flat side up, to take the filling
                float high = BenchRig.LocalBounds(_bottom[i], Rig.Root).size.y;
                _bottom[i].localRotation = Quaternion.Euler(180f, 0f, 0f);
                _bottom[i].localPosition += new Vector3(0f, high, 0f);
                _top[i] = Half("macaron_top", new Vector3(x, 0.012f, Wait));
            }
        }

        Transform Half(string id, Vector3 at)
        {
            GameObject pastry;
            var h = Rig.Pastry(id, LaterSteps.Plain(_bake), _bake / 100f, Rig.Root, out pastry);
            BenchRig.Fit(h, at, Wide, Wide);
            return h;
        }

        protected override void OnGesture(Grip grip)
        {
            int i = Model.Feed(Gesture, grip);
            if (i < 0) return;
            float x = SandwichModel.X(i);
            if (Model.State[i] == 1)
            {
                _fill[i] = Rig.Part("Filling", Rig.Tool("filling_dot"), Rig.Place.cream, new Vector3(x, 0.066f, -0.02f), new Vector3(Wide * 0.55f, 0.03f, Wide * 0.55f));
                BenchSound.Pour();
            }
            else { _drop[i] = Rig.Still ? 1f : 0.001f; BenchSound.Pop(); if (Rig.Still) Close(i); }
            Rig.Puff(Rig.BenchToUnits(x, 0.1f, -0.02f), 3);
        }

        /// <summary>The two halves and the filling become the macaron she will see in the case.</summary>
        void Close(int i)
        {
            BenchRig.Kill(_bottom[i].gameObject); BenchRig.Kill(_top[i].gameObject); if (_fill[i] != null) BenchRig.Kill(_fill[i].gameObject);
            GameObject pastry;
            var h = Rig.Pastry(Spec.RecipeId, Look(), _bake / 100f, Rig.Root, out pastry);
            BenchRig.Fit(h, new Vector3(SandwichModel.X(i), 0.012f, -0.02f), Wide, Wide);
            _drop[i] = 2f;
        }

        string Look() { var l = new BenchLook { Bake = _bake }; l.AddTopping('c', 0f, 0f); return l.Encode(); }

        protected override void Animate(float dt, Vector2 units)
        {
            for (int i = 0; i < SandwichModel.Pieces; i++)
            {
                if (_drop[i] <= 0f || _drop[i] > 1f) continue;
                _drop[i] = Mathf.Min(1f, _drop[i] + dt * 3.5f);
                float k = _drop[i];
                _top[i].localPosition = Vector3.Lerp(new Vector3(SandwichModel.X(i), 0.012f, Wait), new Vector3(SandwichModel.X(i), 0.084f, -0.02f), k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.1f);
                if (k >= 1f) Close(i);
            }
            if (!Model.Complete) return;
            _done += dt;
            if (_done < 0.8f) return;
            BakeSession.Look = BenchLook.Decode(Look());
            Finish(3, Look());
        }

        protected override bool Next(out Vector2 from, out Vector2 to)
        {
            from = to = Vector2.zero;
            int i = Model.Next();
            if (i < 0) return false;
            from = to = Rig.BenchToUnits(SandwichModel.X(i), Plane, -0.02f);
            return true;
        }
    }

    /// <summary>Drag along each eclair and the chocolate follows.</summary>
    public sealed class SpreadStep : BenchStep
    {
        public SpreadModel Model { get; private set; }
        Transform[] _choc;
        float[] _half;
        Transform _tool;
        float _done;
        int _bake;

        public override string Probe() { return base.Probe() + " step=spread" + (Model != null ? " left=" + Model.Next() : ""); }

        protected override void Build()
        {
            var piped = LaterSteps.Piped;
            Model = new SpreadModel(piped != null && piped.Length > 0 ? piped.Length : 4);
            Plane = 0.07f; _done = 0f;
            _bake = BakeSession.Look.Bake < 0 ? 100 : BakeSession.Look.Bake;
            int n = Model.Pieces;
            _choc = new Transform[n]; _half = new float[n];
            Rig.Part("Board", null, Rig.Place.paper, Vector3.zero, new Vector3(1.34f, 0.012f, 0.58f));
            string iced = Look();
            for (int i = 0; i < n; i++)
            {
                GameObject pastry;
                var h = Rig.Pastry(Spec.RecipeId, iced, _bake / 100f, Rig.Root, out pastry);
                var top = pastry.transform.Find("toppings");
                if (top != null) top.gameObject.SetActive(false);
                _choc[i] = top;
                Bounds b = BenchRig.LocalBounds(h, h);   // the eclair itself: the chocolate lies inside its ends
                float len = piped != null && piped.Length == n ? Mathf.Clamp(piped[i], 0.26f, 0.44f) : Lanes.Standard;
                float wide = Mathf.Min(0.11f, Lanes.Pitch(n) * 0.66f), sz = wide / Mathf.Max(1e-4f, b.size.z);
                h.localScale = new Vector3(len / Mathf.Max(1e-4f, b.size.x), sz, sz);
                h.localRotation = Quaternion.Euler(0f, -90f, 0f);
                h.localPosition = new Vector3(Lanes.X(i, n), 0.012f - b.min.y * sz, 0f);
                _half[i] = b.size.x * 0.5f * 0.93f;
            }
            _tool = Rig.Part("Knife", Rig.Tool("knife"), Rig.Place.metal, new Vector3(0.78f, 0f, -0.1f), new Vector3(0.3f, 0.045f, 0.065f), null, true);
            _tool.localRotation = Quaternion.Euler(0f, -90f, 0f);
        }

        string Look() { var l = new BenchLook { Bake = _bake }; l.AddTopping('k', 0f, 0f); return l.Encode(); }

        protected override void OnGesture(Grip grip)
        {
            bool was = false;
            int before = Model.Next();
            int i = Model.Feed(Gesture, grip);
            if (i < 0) return;
            was = Model.Done(i);
            if (_choc[i] != null)
            {
                float c = Model.Covered(i);
                _choc[i].gameObject.SetActive(c > 0.01f);
                _choc[i].localScale = new Vector3(c, 1f, 1f);
                // the toppings object shares the eclair's middle: moved so the chocolate covers lo..hi
                _choc[i].localPosition = new Vector3(((Model.Lo[i] + Model.Hi[i]) * 0.5f - 0.5f) * 2f * _half[i], 0f, 0f);
            }
            if (was) { BenchSound.Pop(); Rig.Puff(Rig.BenchToUnits(Lanes.X(i, Model.Pieces), 0.1f, 0f), 4); }
            else if (before >= 0 && grip == Grip.Ended) BenchSound.Tap();
        }

        protected override void Animate(float dt, Vector2 units)
        {
            Vector2 tip = Gesture.Active ? Gesture.Last : new Vector2(0.78f, -0.1f);
            _tool.localPosition = new Vector3(tip.x, Gesture.Active ? 0.1f : 0f, tip.y - (Gesture.Active ? 0.12f : 0f));
            if (!Model.Complete) return;
            _done += dt;
            if (_done < 0.8f) return;
            BakeSession.Look = BenchLook.Decode(Look());
            Finish(3, Look());
        }

        protected override bool Next(out Vector2 from, out Vector2 to)
        {
            from = to = Vector2.zero;
            int i = Model.Next();
            if (i < 0) return false;
            float x = Lanes.X(i, Model.Pieces);
            from = Rig.BenchToUnits(x, Plane, -Lanes.Standard * 0.5f); to = Rig.BenchToUnits(x, Plane, Lanes.Standard * 0.5f);
            return true;
        }
    }

    /// <summary>Shake sugar over a madeleine: as much as she likes, or none.</summary>
    public sealed class SugarStep : BenchStep
    {
        public DecorateModel Model { get; private set; }
        Transform _holder, _shaker;
        BenchButton _undo, _ok;
        Vector3 _scale, _position;
        float _topY, _shake;

        public override string Probe() { return base.Probe() + " step=sugar" + (Model != null ? " mine=" + Model.Mine + " top=" + _topY.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) : ""); }

        protected override void Build()
        {
            var look = BakeSession.Look;
            if (look.Bake < 0) look.Bake = 100;
            Rig.Part("Board", null, Rig.Place.paper, Vector3.zero, new Vector3(0.9f, 0.015f, 0.64f));
            GameObject pastry;
            _holder = Rig.Pastry(Spec.RecipeId, LaterSteps.Plain(look.Bake), look.Bake / 100f, Rig.Root, out pastry);
            BenchRig.Fit(_holder, new Vector3(0f, 0.015f, 0f), 0.62f, 0.44f);
            _scale = _holder.localScale; _position = _holder.localPosition;
            Bounds b = BenchRig.LocalBounds(_holder, Rig.Root);
            _topY = b.max.y; Plane = _topY; _shake = 0f;
            Model = new DecorateModel(LaterSteps.Plain(look.Bake), b.extents.x, b.extents.z, 0, 'p');
            _shaker = Rig.Part("Shaker", Rig.Tool("shaker"), Rig.Place.metal, new Vector3(0.62f, 0f, 0.05f), new Vector3(0.14f, 0.2f, 0.14f), null, true);
            _undo = Rig.Button("undo", "", new Vector2(-220f, 70f), new Vector2(160f, 96f), BenchRig.Blue);
            Rig.UndoIcon(_undo);
            _ok = Rig.Button("done", Rig.Line("btn.done"), new Vector2(220f, 70f), new Vector2(220f, 96f), BenchRig.Sage);
            Refresh();
        }

        void Rebuild()
        {
            var parent = _holder.parent;
            BenchRig.Kill(_holder.gameObject);
            GameObject pastry;
            _holder = Rig.Pastry(Spec.RecipeId, Model.Look.Encode(), Model.Look.Bake / 100f, parent, out pastry);
            _holder.localScale = _scale; _holder.localPosition = _position;
        }

        void Refresh() { _undo.Enable(Model.CanUndo); _ok.Enable(true); }

        void Changed() { _shake = 1f; Rebuild(); Refresh(); BenchSound.Tap(); }

        protected override void OnButton(BenchButton b)
        {
            if (b == _undo) { if (Model.Undo()) { Rebuild(); Refresh(); BenchSound.Tap(); } }
            else if (b == _ok)
            {
                BakeSession.Look = BenchLook.Decode(Model.Look.Encode());
                Finish(3, Model.Look.Encode());   // some or none: both are right
            }
        }

        protected override void OnGesture(Grip grip)
        {
            if (grip == Grip.Held && !Gesture.IsTap) { if (Model.Spread('p', Gesture.Last)) Changed(); }
            else if (grip == Grip.Ended) { if (!Model.Stroking && Model.Place('p', Gesture.Last)) Changed(); Model.EndStroke(); }
            else if (grip == Grip.Cancelled) Model.EndStroke();
        }

        protected override void Dropped() { if (Model != null) Model.EndStroke(); }

        protected override void Animate(float dt, Vector2 units)
        {
            _shake = Mathf.Max(0f, _shake - dt * 4f);
            Vector2 p = Gesture.Active ? Gesture.Last : new Vector2(0.62f, 0.05f);
            _shaker.localPosition = Gesture.Active ? new Vector3(p.x + 0.13f, _topY + 0.22f, p.y) : new Vector3(p.x, 0f, p.y);   // tipped, its holes over her finger
            float tilt = Gesture.Active ? 140f + (Rig.Still ? 0f : Mathf.Sin(_shake * Mathf.PI * 4f) * 18f) : 0f;
            _shaker.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }

        protected override bool Next(out Vector2 from, out Vector2 to)
        {
            if (Model.Mine > 0) { from = to = _ok.At; return true; }
            from = Rig.BenchToUnits(-0.2f, _topY, 0f); to = Rig.BenchToUnits(0.2f, _topY, 0f);
            return true;
        }
    }
}
