using UnityEngine;
using UnityEngine.UI;

namespace WorldTour.World.Bake22.Bench
{
    /// <summary>Tap or drag toppings on, drag them off, undo. It is hers: any choice is good.</summary>
    public sealed class DecorateStep : BenchStep
    {
        const float Pitch = 104f;
        static readonly Color[] Icon = {
            new Color(1f, 0.97f, 0.90f), new Color(0.97f, 0.66f, 0.74f), new Color(0.36f, 0.21f, 0.12f), new Color(0.88f, 0.20f, 0.22f),
            new Color(0.76f, 0.12f, 0.40f), new Color(0.36f, 0.68f, 0.34f), new Color(0.90f, 0.94f, 1f) };

        public DecorateModel Model { get; private set; }
        readonly BenchButton[] _tray = new BenchButton[7];
        BenchButton _undo, _ok;
        Transform _holder, _ghost, _plate;
        Image _chosen;
        Vector3 _scale, _position;
        float _squash, _topY;
        int _carry = -1;
        bool _dragging, _painting;
        char _ghostKind;

        public override string Probe() { return base.Probe() + (Model != null ? " mine=" + Model.Mine + " top=" + _topY.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) : ""); }

        protected override void Build()
        {
            var place = Rig.Place;
            var look = BakeSession.Look;
            if (look.Bake < 0) look.Bake = 100;
            _carry = -1; _dragging = false; _painting = false; _squash = 0f; _ghost = null; _ghostKind = ' ';
            // fit once from the plain pastry, so toppings never change its size on the bench
            var plain = new BenchLook { Bake = look.Bake }; plain.Slashes.AddRange(look.Slashes);
            GameObject pastry;
            _holder = Rig.Pastry(Spec.RecipeId, plain.Encode(), look.Bake / 100f, Rig.Root, out pastry);
            _plate = Rig.Part("Board", null, place.paper, Vector3.zero, new Vector3(0.96f, 0.015f, 0.66f));
            BenchRig.Fit(_holder, new Vector3(0f, 0.015f, 0f), 0.82f, 0.56f);
            _scale = _holder.localScale; _position = _holder.localPosition;
            Bounds b = BenchRig.LocalBounds(_holder, Rig.Root);
            _topY = b.max.y; Plane = _topY;
            char start = 'c';
            int want = System.Array.IndexOf(BenchLook.MeshIds, (Spec.Ingredient ?? "").ToLowerInvariant());
            if (want >= 0) start = BenchLook.Kinds[want];
            Model = new DecorateModel(look.Encode(), b.extents.x, b.extents.z, Spec.Count, start);
            Rebuild();

            _chosen = BenchRig.Image(Rig.Ui, "Chosen", null, BenchRig.Ink, Vector2.zero, new Vector2(Pitch - 2f, 118f));
            for (int i = 0; i < _tray.Length; i++)
            {
                var at = new Vector2(BenchLayout.RowX(i, _tray.Length, Pitch), 72f);
                _tray[i] = Rig.Button("top" + i, "", at, new Vector2(Pitch - 12f, 108f), BenchRig.Cream);
                BenchRig.Image(_tray[i].Rt, "Rim", BenchRig.Disc(), new Color(BenchRig.Ink.r, BenchRig.Ink.g, BenchRig.Ink.b, 0.5f), new Vector2(0f, 68f), new Vector2(58f, 58f));   // so the cream shows on the cream button
                BenchRig.Image(_tray[i].Rt, "Icon", BenchRig.Disc(), Icon[i], new Vector2(0f, 68f), new Vector2(52f, 52f));
                var text = Rig.Label(_tray[i].Rt, Rig.Line("top." + BenchLook.MeshIds[i]), new Vector2(0f, 20f), new Vector2(Pitch - 16f, 34f), 20f, BenchRig.Ink);
                text.enableWordWrapping = false;
            }
            _undo = Rig.Button("undo", "", new Vector2(-220f, 200f), new Vector2(160f, 92f), BenchRig.Blue);
            Rig.UndoIcon(_undo);
            _ok = Rig.Button("done", Rig.Line("btn.done"), new Vector2(220f, 200f), new Vector2(200f, 92f), BenchRig.Sage);
            Select(Model.Selected);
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

        void Refresh() { _undo.Enable(Model.CanUndo); _ok.Enable(Model.CanFinish); }

        void Changed()
        {
            _squash = 1f;
            Rebuild(); Refresh();
            BenchSound.Pop();
        }

        void Select(char kind)
        {
            Model.Selected = kind;
            int i = BenchLook.KindIndex(kind);
            _chosen.rectTransform.anchoredPosition = _tray[i].At;
        }

        void Ghost(char kind, Vector2 p, bool show)
        {
            if (!show) { if (_ghost != null) _ghost.gameObject.SetActive(false); return; }
            if (_ghost == null || _ghostKind != kind)
            {
                if (_ghost != null) BenchRig.Kill(_ghost.gameObject);
                _ghostKind = kind;
                var place = Rig.Place;
                int i = BenchLook.KindIndex(kind);
                Material[] m = { place.cream, place.glaze, place.chocolate, place.fruit, place.fruit, place.leaf, place.flour };
                Mesh mesh = Rig.Meshes != null ? Rig.Meshes.Topping(BenchLook.MeshIds[i]) : null;
                _ghost = Rig.Part("Ghost", mesh, m[i], Vector3.zero, new Vector3(0.09f, 0.06f, 0.09f));
            }
            _ghost.gameObject.SetActive(true);
            _ghost.localPosition = new Vector3(p.x, _topY + 0.04f, p.y);
        }

        protected override void OnButton(BenchButton b)
        {
            if (b == _undo) { if (Model.Undo()) { Rebuild(); Refresh(); BenchSound.Tap(); } return; }
            if (b == _ok) { if (Model.CanFinish) Done(); return; }
            for (int i = 0; i < _tray.Length; i++)
                if (b == _tray[i]) { Select(BenchLook.Kinds[i]); _dragging = true; BenchSound.Tap(); }
        }

        protected override void OnButtonUp(BenchButton b, Vector2 units)
        {
            if (!_dragging) return;
            _dragging = false;
            Ghost(Model.Selected, Vector2.zero, false);
            // dragged out of the tray and let go on the pastry
            Vector2 p;
            if (!b.Contains(units) && Rig.TryBench(_screen, Plane, out p) && Model.Place(Model.Selected, p)) Changed();
        }

        protected override void Dropped() { _dragging = false; _carry = -1; _painting = false; if (Model != null) { Model.EndStroke(); Ghost(Model.Selected, Vector2.zero, false); } }

        protected override void OnGesture(Grip grip)
        {
            if (grip == Grip.Began)
            {
                _carry = Model.Pick(Gesture.Start);
                // spreading over the same stuff paints on; anything else under the finger is picked up
                if (_carry >= 0 && DecorateModel.Spreads(Model.Selected) && Model.Look.Toppings[_carry].Kind == Model.Selected) _carry = -1;
                _painting = _carry < 0 && DecorateModel.Spreads(Model.Selected);
            }
            else if (grip == Grip.Held)
            {
                if (_painting && !Gesture.IsTap)
                {
                    bool painted = !Model.Stroking && Model.Spread(Model.Selected, Gesture.Start);
                    if (Model.Spread(Model.Selected, Gesture.Last) || painted) Changed();
                }
            }
            else if (grip == Grip.Ended)
            {
                // a drag moves or removes what she picked up; a tap always places (on top of what is there)
                if (_carry >= 0 && !Gesture.IsTap) { Model.Drop(_carry, Gesture.Last); Changed(); }
                else if (!Model.Stroking && Model.Place(Model.Selected, Gesture.Last)) Changed();
                _carry = -1; _painting = false; Model.EndStroke();
                Ghost(Model.Selected, Vector2.zero, false);
            }
            else if (grip == Grip.Cancelled) { _carry = -1; _painting = false; Model.EndStroke(); Ghost(Model.Selected, Vector2.zero, false); }
        }

        void Done()
        {
            BakeSession.Look = BenchLook.Decode(Model.Look.Encode());
            Finish(BenchStars.Decorate(Model.Mine), Model.Look.Encode());
        }

        Vector2 _screen;
        protected override void Pointer(Vector2 screen) { _screen = screen; }

        protected override void Animate(float dt, Vector2 units)
        {
            Vector2 p;
            if (_dragging && Rig.TryBench(_screen, Plane, out p)) Ghost(Model.Selected, p, true);
            else if (Gesture.Active && _carry >= 0 && _carry < Model.Look.Toppings.Count && !Gesture.IsTap) Ghost(Model.Look.Toppings[_carry].Kind, Gesture.Last, true);
            _squash = Mathf.Max(0f, _squash - dt * 5f);
            float s = Rig.Still ? 0f : Mathf.Sin(_squash * Mathf.PI) * 0.05f;
            _holder.localScale = new Vector3(_scale.x * (1f + s), _scale.y * (1f - s), _scale.z * (1f + s));
        }

        protected override bool Next(out Vector2 from, out Vector2 to)
        {
            if (Model.Mine > 0 && Model.CanFinish) { from = to = _ok.At; return true; }
            from = _tray[BenchLook.KindIndex(Model.Selected)].At;
            to = Rig.BenchToUnits(0f, _topY, 0f);
            return true;
        }
    }
}
