using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WorldTour.World.Bake22.Bench
{
    /// <summary>Scoop or pour up to the marked line.</summary>
    public sealed class MeasureStep : BenchStep
    {
        const float BowlX = -0.18f, SourceX = 0.30f, GaugeH = 380f, GaugeW = 96f;
        public MeasureModel Model { get; private set; }
        Transform _mound, _source, _stream;   // POL35: _stream
        float _holding, _tip, _moundH;
        TextMeshProUGUI _now;
        Image _fill;
        BenchButton _add, _back, _ok;
        float _dip, _squash, _shownFill, _gaugeX, _gaugeY;
        int _shown = -1;
        bool _fromBench, _onBowl;

        public override string Probe() { return base.Probe() + (Model != null ? " amount=" + Model.Amount + " target=" + Model.Target : ""); }

        protected override void Build()
        {
            Model = new MeasureModel(Spec.TargetNum, Spec.TargetDen, Spec.ToolNum, Spec.ToolDen, Spec.Unit);
            _shown = -1; _dip = _squash = _shownFill = 0f; _fromBench = _onBowl = false;
            var place = Rig.Place;
            Rig.Part("Bowl", Rig.Tool("bowl"), place.paper, new Vector3(BowlX, 0f, 0.02f), new Vector3(0.52f, 0.16f, 0.52f), null, true);
            _mound = Spec.Ingredient == "water" ? Rig.Part("Filling", Rig.Tool("water"), place.glaze, new Vector3(BowlX, 0.07f, 0.02f), new Vector3(0.36f, 0.06f, 0.36f))   // BAKES31
                : Rig.Part("Filling", Rig.Ball(), Filling(), new Vector3(BowlX, 0.11f, 0.02f), new Vector3(0.38f, 0.15f, 0.38f), null, false, true);
            _source = Rig.Part("Source", Rig.Tool(Model.Pour ? "jug" : "cup"), place.metal, new Vector3(SourceX, 0f, 0.02f), Model.Pour ? new Vector3(0.34f, 0.32f, 0.3f) : new Vector3(0.34f, 0.16f, 0.3f), null, true);

            // POL35: the stream from the jug, hidden until she pours
            _holding = _tip = 0f; _stream = null; _moundH = Spec.Ingredient == "water" ? 0.06f : 0.15f;
            if (Model.Pour && PourStream.On && !Rig.Still)
            {
                // BUILD35: the bowl's own water mesh drawn out into a round column: water keeps its blue (the glaze material is pink icing)
                _stream = Rig.Part("Stream", Rig.Tool("water"), Filling(), Vector3.zero, new Vector3(PourStream.Width, 1f, PourStream.Width), null, false, Spec.Ingredient != "water");
                _stream.gameObject.SetActive(false);
            }

            _gaugeX = Mathf.Min(500f, Rig.HalfWidth - 80f); _gaugeY = 190f;
            var back = BenchRig.Image(Rig.Ui, "Gauge", null, BenchRig.Cream, new Vector2(_gaugeX, _gaugeY + GaugeH * 0.5f), new Vector2(GaugeW + 16f, GaugeH + 16f));
            _fill = BenchRig.Image(Rig.Ui, "Fill", null, Model.Pour ? BenchRig.Blue : new Color(0.95f, 0.82f, 0.55f), new Vector2(_gaugeX, _gaugeY), new Vector2(GaugeW, 0f));
            _fill.rectTransform.pivot = new Vector2(0.5f, 0f);
            // a mark for each tool-full, so the fraction can be seen
            int marks = Model.Capacity / Model.Tool;
            if (marks <= 30)
                for (int i = 1; i <= marks; i++) BenchRig.Image(Rig.Ui, "Tick", null, new Color(0.23f, 0.17f, 0.13f, 0.35f), new Vector2(_gaugeX - GaugeW * 0.25f, HeightOf(i * Model.Tool)), new Vector2(GaugeW * 0.5f, 3f));
            BenchRig.Image(Rig.Ui, "Line", null, BenchRig.Coral, new Vector2(_gaugeX, HeightOf(Model.Target)), new Vector2(GaugeW + 44f, 9f));
            var goal = BenchRig.Image(Rig.Ui, "Goal", null, BenchRig.Coral, new Vector2(_gaugeX - GaugeW * 0.5f - 92f, HeightOf(Model.Target)), new Vector2(120f, 56f));
            Rig.LabelIn(goal, Model.Goal.Rich(), 34f, Color.white);
            var nowPanel = BenchRig.Image(Rig.Ui, "Now", null, BenchRig.Cream, new Vector2(_gaugeX - 40f, _gaugeY + GaugeH + 72f), new Vector2(210f, 92f));
            _now = Rig.LabelIn(nowPanel, "", 52f, BenchRig.Ink);

            string unit = UnitWord(Model.Goal);
            if (unit.Length > 0) Rig.Label(null, unit, new Vector2(_gaugeX, _gaugeY - 28f), new Vector2(180f, 34f), 28f, BenchRig.Ink);
            string thing = string.IsNullOrEmpty(Spec.Ingredient) ? "" : Rig.Line("ing." + Spec.Ingredient);
            var need = BenchRig.Image(Rig.Ui, "Need", null, BenchRig.Cream, new Vector2(-Mathf.Min(360f, Rig.HalfWidth - 190f), 230f), new Vector2(340f, 130f));
            Rig.LabelIn(need, Rig.Fill("card.need", "amount", Model.Goal.Rich() + " " + unit).Replace("{thing}", thing) + "\n" +
                Rig.Fill(Model.Pour ? "card.pour" : "card.scoop", "amount", Model.ToolSize.Rich() + " " + UnitWord(Model.ToolSize)), 26f, BenchRig.Ink);

            _back = Rig.Button("back", Rig.Line("btn.back_scoop"), new Vector2(-270f, 70f), new Vector2(220f, 96f), BenchRig.Blue);
            _add = Rig.Button("add", thing, new Vector2(0f, 76f), new Vector2(250f, 112f), BenchRig.Gold);
            _ok = Rig.Button("done", Rig.Line("btn.done"), new Vector2(270f, 70f), new Vector2(220f, 96f), BenchRig.Sage);
            Refresh();
        }

        Material Filling()
        {
            string i = (Spec.Ingredient ?? "").ToLowerInvariant();
            var p = Rig.Place;
            if (i.Contains("butter")) return p.butter;
            if (i.Contains("milk") || i.Contains("cream")) return p.cream;
            if (i.Contains("water")) return p.glaze;
            if (i.Contains("chocolate")) return p.chocolate;
            return p.flour;
        }

        string UnitWord(Frac amount)
        {
            if (string.IsNullOrEmpty(Spec.Unit)) return "";
            return Rig.Line("unit." + (Spec.Unit == "cup" && amount.Value > 1f ? "cups" : Spec.Unit));
        }

        float HeightOf(int amount) { return _gaugeY + GaugeH * Mathf.Clamp01((float)amount / Model.Capacity); }

        void Added()
        {
            _dip = 1f; _squash = 1f;
            if (Model.Pour) BenchSound.Pour(); else BenchSound.Scoop();
            if (!Model.Pour) Rig.Puff(Rig.BenchToUnits(BowlX, 0.2f, 0f), 4);
            if (Model.Over) { FirstTry = false; Rig.ShowHint(Model.Pour ? "fix.pour.over" : "fix.scoop.over"); }
            Refresh();
        }

        void Took() { if (Model.TakeBack()) { FirstTry = false; _squash = 1f; BenchSound.Tap(); Refresh(); if (!Model.Over) Rig.HideHint(); } }

        void Refresh()
        {
            _ok.Enable(Model.AtLine);
            _back.Enable(Model.Amount > 0);
            if (_shown == Model.Amount) return;
            _shown = Model.Amount;
            _now.text = Model.Now.Rich();
            _now.color = Model.AtLine ? BenchRig.Green : Model.Over ? BenchRig.Orange : BenchRig.Ink;
        }

        protected override void OnButton(BenchButton b)
        {
            if (b == _add) { _holding = PourStream.Linger; if (Model.Hold(true, 0f)) Added(); }   // POL35
            else if (b == _back) Took();
            else if (b == _ok && Model.AtLine) Finish(BenchStars.Measure(Model.Overshoots));
        }

        protected override void OnButtonHeld(BenchButton b, float dt) { if (b != _add) return; _holding = PourStream.Linger; if (Model.Hold(false, dt)) Added(); }   // POL35

        protected override void OnGesture(Grip grip)
        {
            if (grip == Grip.Began)
            {
                _fromBench = Vector2.Distance(Gesture.Start, new Vector2(SourceX, 0.02f)) < 0.3f;
                _onBowl = !_fromBench && Vector2.Distance(Gesture.Start, new Vector2(BowlX, 0.02f)) < 0.36f;
                if (_fromBench && Model.Hold(true, 0f)) Added();
            }
            else if (grip == Grip.Ended) { if (_onBowl && Gesture.IsTap) Took(); _fromBench = _onBowl = false; }
            else if (grip == Grip.Cancelled) _fromBench = _onBowl = false;
        }

        protected override void Animate(float dt, Vector2 units)
        {
            if (_fromBench && Gesture.Active && Model.Hold(false, dt)) Added();
            float k = Rig.Still ? 1f : 1f - Mathf.Exp(-12f * dt);
            _shownFill = Mathf.Lerp(_shownFill, (float)Model.Amount / Model.Capacity, k);
            var size = new Vector2(GaugeW, Mathf.Round(GaugeH * _shownFill));
            if (_fill.rectTransform.sizeDelta != size) _fill.rectTransform.sizeDelta = size;
            _dip = Mathf.Max(0f, _dip - dt * 4f);
            _squash = Mathf.Max(0f, _squash - dt * 5f);
            float h = Mathf.Clamp01((float)Model.Amount / Model.Target);
            float s = Rig.Still ? 0f : Mathf.Sin(_squash * Mathf.PI) * 0.18f;
            _mound.gameObject.SetActive(Model.Amount > 0);
            _mound.localScale = new Vector3(0.55f + 0.45f * h + s, (0.5f + 0.5f * h) * (1f - s), 0.55f + 0.45f * h + s);
            if (_fromBench && Gesture.Active) _holding = PourStream.Linger;   // POL35
            bool flows = _stream != null && PourStream.Flows(_holding, Model.Waiting, Model.Amount, Model.Tool, Model.Capacity);
            _holding = Mathf.Max(0f, _holding - dt);
            _tip = Mathf.MoveTowards(_tip, flows ? 1f : 0f, dt * 8f);
            float dip = Mathf.Max(_dip, _tip);
            float tilt = Rig.Still ? 0f : dip * (Model.Pour ? 55f : 30f);
            _source.localRotation = Quaternion.Euler(0f, 0f, tilt);
            _source.localPosition = PourPose.At(Model.Pour, SourceX, Rig.Still, dip);   // POL33
            if (_stream != null)
            {
                bool show = flows && _tip >= PourStream.ShowAt;
                _stream.gameObject.SetActive(show);
                if (show)
                {
                    Vector3 lip = Rig.Root.InverseTransformPoint(_source.GetChild(0).TransformPoint(PourStream.JugLip)), bottom; float length;
                    PourStream.Span(lip, _mound.gameObject.activeSelf ? _mound.localPosition.y + _moundH * _mound.localScale.y - 0.02f : 0.03f, out bottom, out length);
                    _stream.localPosition = bottom;
                    _stream.localScale = new Vector3(1f, length, 1f);
                }
            }
        }

        protected override void OnHint() { Rig.Puff(new Vector2(_gaugeX, HeightOf(Model.Target)), 8); }

        protected override bool Next(out Vector2 from, out Vector2 to)
        {
            BenchButton b = Model.AtLine ? _ok : Model.Over ? _back : _add;
            from = to = b.At;
            return true;
        }
    }

    /// <summary>Push and pull until the dough is smooth.</summary>
    public sealed class KneadStep : BenchStep
    {
        public KneadModel Model { get; private set; }
        Transform _dough;
        readonly Transform[] _lumps = new Transform[6];
        Image _bar;
        float _squash, _vel, _yaw;
        Vector2 _offset;

        protected override void Build()
        {
            Model = new KneadModel();
            _squash = _vel = _yaw = 0f; _offset = Vector2.zero;
            Plane = 0.1f;
            _dough = new GameObject("Dough").transform; _dough.SetParent(Rig.Root, false);
            var turn = new GameObject("Turn").transform; turn.SetParent(_dough, false);
            Rig.Part("Ball", Rig.Ball(), Rig.Place.dough, Vector3.zero, new Vector3(0.52f, 0.22f, 0.46f), turn);
            for (int i = 0; i < _lumps.Length; i++)
            {
                float a = i * 2.4f, r = 0.04f + 0.024f * i;
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                float y = 0.22f * Mathf.Sqrt(Mathf.Max(0f, 1f - (x * x) / (0.26f * 0.26f) - (z * z) / (0.23f * 0.23f))) * 0.5f + 0.074f;
                _lumps[i] = Rig.Part("Lump", Rig.Ball(), Rig.Place.dough, new Vector3(x, y, z), new Vector3(0.12f, 0.036f, 0.11f), turn);
            }
            var back = BenchRig.Image(Rig.Ui, "BarBack", null, BenchRig.Cream, new Vector2(0f, 60f), new Vector2(520f, 40f));
            _bar = BenchRig.Image(back.rectTransform, "Bar", null, BenchRig.Sage, new Vector2(-250f, 20f), new Vector2(0f, 24f));
            _bar.rectTransform.pivot = new Vector2(0f, 0.5f);
        }

        protected override void OnGesture(Grip grip)
        {
            if (Model.Feed(Gesture, grip))
            {
                BenchSound.Knead();
                Rig.Puff(Rig.BenchToUnits(Gesture.Last.x, 0.1f, Gesture.Last.y), 3);
                _vel += 2f;
            }
        }

        protected override void Animate(float dt, Vector2 units)
        {
            // a damped spring back to round
            float target = Model.Holding ? Model.Squash : 0f;
            if (Rig.Still) _squash = target * 0.4f;
            else
            {
                _vel += (target - _squash) * 160f * dt; _vel *= Mathf.Exp(-9f * dt);
                _squash = Mathf.Clamp(_squash + _vel * dt, -0.4f, 1.2f);
            }
            Model.Squash = Mathf.Max(0f, Model.Squash - dt * 1.5f);
            Vector2 pull = Model.Holding ? Vector2.ClampMagnitude((Gesture.Last - Gesture.Start) * 0.35f, 0.1f) : Vector2.zero;
            _offset = Vector2.Lerp(_offset, pull, 1f - Mathf.Exp(-10f * dt));
            _dough.localPosition = new Vector3(_offset.x, 0f, _offset.y);
            float want = -Mathf.Atan2(Model.Stretch.y, Model.Stretch.x) * Mathf.Rad2Deg;
            if (Mathf.Abs(Mathf.DeltaAngle(_yaw, want)) > 90f) want += 180f;   // a pull and a push lie on the same line
            _yaw = Mathf.LerpAngle(_yaw, want, 1f - Mathf.Exp(-12f * dt));
            _dough.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            _dough.localScale = new Vector3(1f + 0.32f * _squash, 1f - 0.34f * _squash, 1f - 0.08f * _squash);
            var turn = _dough.GetChild(0);
            turn.localRotation = Quaternion.Euler(0f, -_yaw, 0f);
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
            from = Rig.BenchToUnits(0f, 0.15f, -0.08f); to = Rig.BenchToUnits(0f, 0.15f, 0.2f);
            return true;
        }
    }

    /// <summary>One third over, then the other. 1, 3, 9, 27.</summary>
    public sealed class FoldStep : BenchStep
    {
        const float W = 1.2f, D = 0.55f, Third = W / 3f;
        public FoldModel Model { get; private set; }
        readonly Transform[] _panel = new Transform[3];
        readonly Transform[] _pivot = new Transform[2];
        Transform _all;
        TextMeshProUGUI _count;
        readonly Image[] _stripes = new Image[27];
        float _spread = 1f, _done;
        int _layers;
        bool _landed0, _told, _skip;
        public const float TellSeconds = 3f;

        float Thick { get { return 0.035f + 0.012f * Model.Made; } }

        protected override void Build()
        {
            Model = new FoldModel(Spec.Count, W);
            _spread = 1f; _done = 0f; _layers = 0; Plane = 0.06f; _told = _skip = false;
            _all = new GameObject("Sheet").transform; _all.SetParent(Rig.Root, false);
            MakePanels();
            var p = BenchRig.Image(Rig.Ui, "Layers", null, BenchRig.Cream, new Vector2(-150f, 92f), new Vector2(240f, 130f));
            _count = Rig.LabelIn(p, "", 36f, BenchRig.Ink);
            // the sheet's edge, seen from the side
            BenchRig.Image(Rig.Ui, "Edge", null, BenchRig.Cream, new Vector2(140f, 92f), new Vector2(280f, 130f));
            for (int i = 0; i < _stripes.Length; i++) _stripes[i] = BenchRig.Image(Rig.Ui, "Stripe", null, Color.white, new Vector2(140f, 92f), new Vector2(250f, 4f));
            ShowLayers();
        }

        void MakePanels()
        {
            while (_all.childCount > 0) { var c = _all.GetChild(0); c.SetParent(null, false); BenchRig.Kill(c.gameObject); }
            var mesh = Rig.Sheet(Third, D, Model.Layers);
            var size = new Vector3(Third - 0.004f, Thick, D);
            _panel[1] = Rig.Part("Middle", mesh, Rig.Place.dough, Vector3.zero, size, _all);
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                var pivot = new GameObject("Hinge").transform; pivot.SetParent(_all, false);
                pivot.localPosition = new Vector3(side * Third * 0.5f, 0f, 0f);
                _pivot[s] = pivot;
                _panel[s == 0 ? 0 : 2] = Rig.Part("Flap", mesh, Rig.Place.dough, new Vector3(side * Third * 0.5f, 0f, 0f), size, pivot);
            }
            _landed0 = false;
        }

        void ShowLayers()
        {
            if (_layers == Model.Layers) return;
            _layers = Model.Layers;
            _count.text = Rig.Fill("card.layers", "n", "<size=170%>" + _layers + "</size>");
            int n = Mathf.Min(_layers, _stripes.Length);
            float h = Mathf.Min(20f, 104f / n);
            for (int i = 0; i < _stripes.Length; i++)
            {
                _stripes[i].gameObject.SetActive(i < n);
                if (i >= n) continue;
                _stripes[i].rectTransform.anchoredPosition = new Vector2(140f, 92f + (i - (n - 1) * 0.5f) * h);
                _stripes[i].rectTransform.sizeDelta = new Vector2(250f, Mathf.Max(2f, h - 1.5f));
                _stripes[i].color = (i & 1) == 0 ? new Color(0.90f, 0.72f, 0.45f) : new Color(1f, 0.86f, 0.35f);
            }
        }

        protected override void OnGesture(Grip grip)
        {
            if (Model.Complete) { if (grip == Grip.Began && _done > 0.3f) _skip = true; return; }
            int misses = Model.Misses;
            if (Model.Feed(Gesture, grip))
            {
                BenchSound.Fold();
                Rig.Puff(Rig.BenchToUnits(0f, 0.12f, 0f), 6);
                if (Model.Side == 1) _landed0 = true;
                else
                {
                    ShowLayers();
                    MakePanels();
                    _spread = Rig.Still ? 1f : 0f;
                }
            }
            if (Model.Misses > misses) { FirstTry = false; Rig.ShowHint("fix.fold"); }
        }

        protected override void Animate(float dt, Vector2 units)
        {
            if (_spread < 1f)
            {
                _spread = Mathf.Min(1f, _spread + dt * 2.2f);
                float k = Mathf.SmoothStep(0f, 1f, _spread);
                _all.localScale = new Vector3(Mathf.Lerp(1f / 3f, 1f, k), Mathf.Lerp(2.2f, 1f, k), 1f);
            }
            else _all.localScale = Vector3.one;
            for (int s = 0; s < 2; s++)
            {
                float turn = s == 0 && _landed0 ? 1f : s == Model.Side && !Model.Complete ? Model.Turn : 0f;
                _pivot[s].localRotation = Quaternion.Euler(0f, 0f, (s == 0 ? -180f : 180f) * turn);
                float lift = turn * Thick * (s == 0 ? 2f : 3f);
                _pivot[s].localPosition = new Vector3((s == 0 ? -1f : 1f) * Third * 0.5f, lift, 0f);
            }
            if (!Model.Complete) return;
            if (!_told)
            {
                // the point of the step, beside the count, until she presses or a few seconds pass
                _told = true; Rig.HideHint();
                var card = BenchRig.Image(Rig.Ui, "Folds", null, new Color(1f, 0.90f, 0.62f, 0.97f), new Vector2(0f, 212f), new Vector2(720f, 80f));
                Rig.LabelIn(card, Rig.Line("card.folds"), 30f, BenchRig.Ink);
            }
            _done += dt;
            if (_done >= TellSeconds || _skip) Finish(3);
        }

        protected override bool Next(out Vector2 from, out Vector2 to)
        {
            float side = -Model.Direction;
            from = Rig.BenchToUnits(side * Third, 0.08f, 0f); to = Rig.BenchToUnits(-side * Third * 0.4f, 0.2f, 0f);
            return !Model.Complete;
        }
    }
}
