using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WorldTour.World.Bake22.Bench
{
    /// <summary>Drag lines for equal pieces. Croissants are cut into triangles with slanting lines.</summary>
    public sealed class CutStep : BenchStep
    {
        const float W = 1.3f, D = 0.45f, H = 0.035f;
        public CutModel Model { get; private set; }
        Transform _sheet, _lines, _pieces, _preview, _knife, _marks;
        BenchButton _undo, _ok;
        TextMeshProUGUI _count;
        TextMeshProUGUI[] _share;
        Image[] _sharePanel;
        bool _triangles;

        public override string Probe() { return base.Probe() + (Model != null ? " cuts=" + Model.Count : ""); }

        protected override void Build()
        {
            Model = new CutModel(Spec.Count, W, D);
            _triangles = (Spec.RecipeId ?? "").ToLowerInvariant().Contains("croissant");
            Plane = H;
            var place = Rig.Place;
            _sheet = Rig.Part("Sheet", Rig.Sheet(W, D, _triangles ? 1 : 0), place.dough, Vector3.zero, new Vector3(W, H, D));
            _lines = Group("Lines"); _pieces = Group("Pieces"); _marks = Group("Marks");
            _preview = Rig.Part("Preview", null, place.wood, new Vector3(0f, H, 0f), new Vector3(0.012f, 0.006f, 1f));
            _preview.gameObject.SetActive(false);
            _knife = Rig.Part("Knife", Rig.Tool("knife"), place.metal, new Vector3(0.78f, 0f, -0.1f), new Vector3(0.34f, 0.05f, 0.07f), null, true);
            _knife.localRotation = Quaternion.Euler(0f, -90f, 0f);
            for (int i = 1; i < Model.Pieces; i++)
            {
                var m = Rig.Part("Mark", null, place.flour, new Vector3((float)i / Model.Pieces * W - W * 0.5f, H, 0f), new Vector3(0.008f, 0.003f, LineLength(i - 1)), _marks);
                m.localRotation = Quaternion.Euler(0f, Slant(i - 1), 0f);
            }
            _marks.gameObject.SetActive(false);
            _sharePanel = new Image[Model.Pieces]; _share = new TextMeshProUGUI[Model.Pieces];
            string fraction = new Frac(1, Model.Pieces).Rich();
            for (int i = 0; i < Model.Pieces; i++)
            {
                _sharePanel[i] = BenchRig.Image(Rig.Ui, "Share", null, BenchRig.Cream, Vector2.zero, new Vector2(66f, 62f));
                _share[i] = Rig.LabelIn(_sharePanel[i], fraction, 30f, BenchRig.Ink);
                _sharePanel[i].gameObject.SetActive(false);
            }
            var c = BenchRig.Image(Rig.Ui, "Count", null, BenchRig.Cream, new Vector2(0f, 70f), new Vector2(290f, 96f));
            _count = Rig.LabelIn(c, "", 28f, BenchRig.Ink);
            _undo = Rig.Button("undo", "", new Vector2(-260f, 70f), new Vector2(160f, 96f), BenchRig.Blue);
            Rig.UndoIcon(_undo);
            _ok = Rig.Button("done", Rig.Line("btn.done"), new Vector2(270f, 70f), new Vector2(220f, 96f), BenchRig.Sage);
            Refresh();
        }

        static void Empty(Transform t) { while (t.childCount > 0) { var c = t.GetChild(0); c.SetParent(null, false); BenchRig.Kill(c.gameObject); } }
        Transform Group(string name) { var t = new GameObject(name).transform; t.SetParent(Rig.Root, false); return t; }
        /// <summary>Degrees the k-th cut leans: none, or alternating for triangles.</summary>
        float Slant(int k) { return _triangles ? (k % 2 == 0 ? -1f : 1f) * Mathf.Atan2(W / Model.Pieces, D) * Mathf.Rad2Deg : 0f; }
        float LineLength(int k) { return D * 1.04f / Mathf.Cos(Slant(k) * Mathf.Deg2Rad); }

        void Refresh()
        {
            Empty(_lines); Empty(_pieces);
            bool all = Model.Complete;
            _sheet.gameObject.SetActive(!all);
            _ok.Enable(all); _undo.Enable(Model.Count > 0);
            _count.text = Rig.Fill("card.pieces", "n", Model.Pieces.ToString()) + "\n" + Model.Count + " / " + (Model.Pieces - 1);
            float[] sizes = Model.Sizes();
            if (!all)
            {
                for (int i = 0; i < Model.Count; i++)
                {
                    var l = Rig.Part("Cut", null, Rig.Place.crust, new Vector3(Model.Cuts[i] * W - W * 0.5f, H, 0f), new Vector3(0.014f, 0.006f, LineLength(i)), _lines);
                    l.localRotation = Quaternion.Euler(0f, Slant(i), 0f);
                }
            }
            else
            {
                float at = -W * 0.5f;
                for (int i = 0; i < Model.Pieces; i++)
                {
                    float w = sizes[i] * W, x = at + w * 0.5f, spread = (i - (Model.Pieces - 1) * 0.5f) * 0.025f;
                    at += w;
                    if (_triangles)
                    {
                        var t = Rig.Part("Piece", Rig.Tri(), Rig.Place.dough, new Vector3(x + spread, 0f, 0f), new Vector3(w * 1.9f, H, D), _pieces);
                        t.localRotation = Quaternion.Euler(0f, i % 2 == 0 ? 0f : 180f, 0f);
                        if (i % 2 == 1) t.localPosition += new Vector3(0f, 0.002f, 0f);
                    }
                    else Rig.Part("Piece", Rig.Sheet(W / Model.Pieces, D, 0), Rig.Place.dough, new Vector3(x + spread, 0f, 0f), new Vector3(Mathf.Max(0.01f, w - 0.006f), H, D), _pieces);
                }
            }
            float left = -W * 0.5f;
            for (int i = 0; i < Model.Pieces; i++)
            {
                _sharePanel[i].gameObject.SetActive(all);
                if (!all) continue;
                float w = sizes[i] * W;
                bool equal = CutMath.LooksEqual(sizes[i], Model.Pieces);
                // equal pieces say their fraction in green; the others are orange and their tag is as tall as the piece is wide
                _sharePanel[i].color = equal ? new Color(0.80f, 0.93f, 0.76f) : new Color(1f, 0.82f, 0.60f);
                _sharePanel[i].rectTransform.sizeDelta = new Vector2(66f, Mathf.Clamp(62f * sizes[i] * Model.Pieces, 30f, 110f));
                _sharePanel[i].rectTransform.anchoredPosition = Rig.BenchToUnits(left + w * 0.5f + (i - (Model.Pieces - 1) * 0.5f) * 0.025f, H, -D * 0.5f - 0.1f);
                _share[i].text = equal ? new Frac(1, Model.Pieces).Rich() : "~";
                left += w;
            }
        }

        void Changed(bool cut)
        {
            if (cut) { BenchSound.Cut(); Rig.Puff(Rig.BenchToUnits(Gesture.Last.x, H, 0f), 3); } else BenchSound.Tap();
            Refresh();
            if (Model.Complete && Model.Worst() > 0.12f) Rig.ShowHint("fix.cut"); else Rig.HideHint();
        }

        protected override void OnGesture(Grip grip)
        {
            if (grip == Grip.Ended)
            {
                _preview.gameObject.SetActive(false);
                int what = Model.Release(Gesture);
                if (what != 0) { if (what < 0) FirstTry = false; Changed(what > 0); }
            }
            else if (grip == Grip.Cancelled) _preview.gameObject.SetActive(false);
        }

        protected override void OnButton(BenchButton b)
        {
            if (b == _undo) { if (Model.Undo()) { FirstTry = false; Changed(false); } }
            else if (b == _ok && Model.Complete)
            {
                float worst = Model.Worst();
                Finish(BenchStars.Cut(worst));
            }
        }

        protected override void Animate(float dt, Vector2 units)
        {
            bool drawing = Gesture.Active && !Gesture.IsTap && !Model.Complete;
            _preview.gameObject.SetActive(drawing);
            Vector2 tip = Gesture.Active ? Gesture.Last : new Vector2(0.78f, -0.1f);
            _knife.localPosition = new Vector3(tip.x, Gesture.Active ? H : 0f, tip.y - (Gesture.Active ? 0.17f : 0f));
            if (!drawing) return;
            Vector2 d = Gesture.Last - Gesture.Start, mid = (Gesture.Last + Gesture.Start) * 0.5f;
            _preview.localPosition = new Vector3(mid.x, H, mid.y);
            _preview.localRotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 0f);
            _preview.localScale = new Vector3(1f, 1f, Mathf.Max(0.001f, d.magnitude));
        }

        protected override void OnHint() { _marks.gameObject.SetActive(true); }

        protected override bool Next(out Vector2 from, out Vector2 to)
        {
            if (Model.Complete) { from = to = _ok.At; return true; }
            // the first equal line that has no cut near it
            int want = 1;
            for (; want < Model.Pieces - 1; want++)
            {
                bool taken = false;
                for (int i = 0; i < Model.Count; i++) if (Mathf.Abs(Model.Cuts[i] - (float)want / Model.Pieces) < 0.4f / Model.Pieces) taken = true;
                if (!taken) break;
            }
            float x = (float)want / Model.Pieces * W - W * 0.5f;
            from = Rig.BenchToUnits(x, H, D * 0.6f); to = Rig.BenchToUnits(x, H, -D * 0.6f);
            return true;
        }
    }

    /// <summary>Roll each piece (or press the tart shell); baguettes then get their slashes.</summary>
    public sealed class ShapeStep : BenchStep
    {
        public ShapeModel Model { get; private set; }
        Transform[] _flat, _roll, _made;
        Transform _tinDough;
        float _squash, _done;

        protected override void Build()
        {
            Model = new ShapeModel(Spec.RecipeId, Spec.Count);
            _squash = _done = 0f; Plane = 0.05f;
            var place = Rig.Place;
            int n = Model.Pieces;
            _flat = new Transform[n]; _roll = new Transform[n]; _made = new Transform[n];
            bool triangle = (Spec.RecipeId ?? "").ToLowerInvariant().Contains("croissant");
            for (int i = 0; i < n; i++)
            {
                Vector2 a = Model.At[i];
                if (Model.Press)
                {
                    Rig.Part("Tin", Rig.Tool("tin"), place.metal, new Vector3(a.x, 0f, a.y), new Vector3(0.72f, 0.1f, 0.72f), null, true);
                    _tinDough = Rig.Part("Shell", Rig.Ball(), place.dough, new Vector3(a.x, 0.02f, a.y), new Vector3(0.6f, 0.06f, 0.6f));
                    continue;
                }
                if (Model.Slashed)
                {
                    // a loaf starts as a soft, round lump that her drags roll out long
                    _flat[i] = Rig.Part("Lump", Rig.Ball(), place.dough, new Vector3(a.x, 0f, a.y), LumpSize(0f));
                    continue;
                }
                // the flat piece hangs from its far end, so rolling takes it up from the near end
                var holder = new GameObject("Flat").transform; holder.SetParent(Rig.Root, false);
                holder.localPosition = new Vector3(a.x, 0f, a.y + Model.HalfD);
                Rig.Part("Dough", triangle ? Rig.Tri() : Rig.Sheet(Model.HalfW * 1.6f, Model.HalfD * 2f, 0), place.dough, new Vector3(0f, 0f, -Model.HalfD),
                    new Vector3(Model.HalfW * (triangle ? 1.9f : 1.5f), 0.03f, Model.HalfD * 2f), holder);
                _flat[i] = holder;
                _roll[i] = Rig.Part("Roll", Rig.Ball(), place.dough, new Vector3(a.x, 0f, a.y - Model.HalfD), new Vector3(Model.HalfW * 1.6f, 0.1f, 0.1f));
                _roll[i].gameObject.SetActive(false);
            }
        }

        /// <summary>A baguette's dough, <paramref name="r"/> 0 a round lump, 1 rolled out long (the part's mesh is already that size at 0).</summary>
        Vector3 LumpSize(float r) { return new Vector3(Model.HalfW * Mathf.Lerp(1.8f, 1.05f, r), Mathf.Lerp(0.13f, 0.085f, r), Model.HalfD * Mathf.Lerp(1.15f, 1.9f, r)); }

        void Finished(int i)
        {
            Vector2 a = Model.At[i];
            if (Model.Press) BenchRig.Kill(_tinDough.gameObject); else { _flat[i].gameObject.SetActive(false); if (_roll[i] != null) _roll[i].gameObject.SetActive(false); }
            GameObject pastry;
            var h = Rig.Pastry(Spec.RecipeId, "", 0f, Rig.Root, out pastry);
            // baguettes lie away from her on the bench: the long side (local x) is turned to z
            bool turned = Model.Slashed;
            float w = Model.Press ? 0.64f : Model.HalfW * 1.7f, d = Model.Press ? 0.64f : Model.HalfD * 2f;
            var at = new Vector3(a.x, Model.Press ? 0.02f : 0f, a.y);
            if (turned)
            {
                BenchRig.Fit(h, Vector3.zero, d, w);
                var turn = new GameObject("Turned").transform; turn.SetParent(Rig.Root, false);
                turn.localPosition = at; turn.localRotation = Quaternion.Euler(0f, -90f, 0f);
                h.SetParent(turn, false);
                _made[i] = turn;
            }
            else { BenchRig.Fit(h, at, w, d); _made[i] = h; }
            Rig.Puff(Rig.BenchToUnits(a.x, 0.1f, a.y), 6);
        }

        protected override void OnGesture(Grip grip)
        {
            int active = grip == Grip.Began ? -1 : Model.Active;
            int what = Model.Feed(Gesture, grip);
            if (what == 1) _squash = 1f;
            else if (what == 2) { BenchSound.Fold(); Finished(active); }
            else if (what == 3) { BenchSound.Cut(); Slash(active); }
        }

        void Slash(int i)
        {
            Bounds b = BenchRig.LocalBounds(_made[i], Rig.Root);
            Vector2 d = Gesture.Last - Gesture.Start, mid = (Gesture.Last + Gesture.Start) * 0.5f;
            float z = Mathf.Clamp(mid.y, b.center.z - b.extents.z * 0.85f, b.center.z + b.extents.z * 0.85f);
            float yaw = ShapeModel.SlashYaw(Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg);
            var s = Rig.Part("Slash", null, Rig.Place.butter, new Vector3(b.center.x, b.max.y - 0.006f, z), new Vector3(b.size.x * 0.75f, 0.012f, 0.018f));
            s.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        protected override void Animate(float dt, Vector2 units)
        {
            _squash = Mathf.Max(0f, _squash - dt * 6f);
            float sq = Rig.Still ? 0f : _squash * 0.08f;
            for (int i = 0; i < Model.Pieces; i++)
            {
                float r = Model.Rolled[i];
                if (r >= 1f) continue;
                if (Model.Press)
                {
                    _tinDough.localScale = new Vector3(0.6f + 0.55f * r + sq, 3f - 2f * r - sq * 3f, 0.6f + 0.55f * r + sq);
                    continue;
                }
                if (Model.Slashed)
                {
                    Vector3 at0 = LumpSize(0f), now = LumpSize(r);
                    _flat[i].localScale = new Vector3(now.x / at0.x + sq, now.y / at0.y - sq, now.z / at0.z);
                    continue;
                }
                _flat[i].localScale = new Vector3(1f, 1f, 1f - 0.85f * r);
                _roll[i].gameObject.SetActive(r > 0.01f);
                _roll[i].localPosition = new Vector3(Model.At[i].x, 0f, Model.At[i].y - Model.HalfD + 2f * Model.HalfD * 0.85f * r);
                _roll[i].localScale = new Vector3(1f + sq, 0.6f + 0.5f * r - sq, 0.6f + 0.6f * r);
            }
            if (!Model.Complete) return;
            _done += dt;
            if (_done < 0.6f) return;
            BakeSession.Look.Slashes.Clear();
            BakeSession.Look.Slashes.AddRange(Model.Look.Slashes);
            Finish(3, BakeSession.Look.Encode());
        }

        protected override bool Next(out Vector2 from, out Vector2 to)
        {
            from = to = Vector2.zero;
            for (int i = 0; i < Model.Pieces; i++)
            {
                Vector2 a = Model.At[i];
                if (Model.Rolled[i] < 1f)
                {
                    from = Rig.BenchToUnits(a.x, 0.05f, a.y - (Model.Press ? 0f : Model.HalfD * 0.8f));
                    to = Model.Press ? from : Rig.BenchToUnits(a.x, 0.05f, a.y + Model.HalfD * 0.8f);
                    return true;
                }
            }
            if (!Model.Slashed) return false;
            for (int i = 0; i < Model.Pieces; i++)
            {
                if (Model.Slashes[i] >= ShapeModel.SlashesEach) continue;
                Vector2 a = Model.At[i];
                float z = a.y + (Model.Slashes[i] - 1) * Model.HalfD * 0.55f;
                from = Rig.BenchToUnits(a.x - 0.12f, 0.12f, z - 0.05f); to = Rig.BenchToUnits(a.x + 0.12f, 0.12f, z + 0.05f);
                return true;
            }
            return false;
        }
    }

    /// <summary>Watch it colour through the oven window; tap the door to take it out.</summary>
    public sealed class BakeStep : BenchStep
    {
        const float BarW = 520f;
        public BakeModel Model { get; private set; }
        Transform _holder, _shelf, _door;
        GameObject _pastry;
        System.Collections.Generic.List<GameObject> _pastries;   // POL33
        Quaternion _doorRest;
        Renderer[] _doorParts;
        BenchButton _out, _again, _keep;
        Image _marker;
        float _shownBake = -1f, _open, _outFor, _glow;
        bool _onDoor;

        public override string Probe() { return base.Probe() + (Model != null ? " level=" + Mathf.RoundToInt(Model.Level * 100f) : ""); }

        protected override Transform View { get { return Rig.Place.ovenView != null ? Rig.Place.ovenView : Rig.Place.benchView; } }

        protected override void Build()
        {
            Model = new BakeModel(Spec.BakeSeconds, Spec.GoldenSeconds, Spec.Calm);
            _shownBake = -1f; _open = _outFor = 0f; _onDoor = false;
            var place = Rig.Place;
            _shelf = new GameObject("Shelf").transform; _shelf.SetParent(Rig.Root, false);
            if (place.ovenShelf != null) _shelf.SetPositionAndRotation(place.ovenShelf.position, place.ovenShelf.rotation);
            Rig.Part("Tray", Rig.Tool("tray"), place.metal, Vector3.zero, new Vector3(0.6f, 0.02f, 0.4f), _shelf, true);
            var look = new BenchLook(); look.Slashes.AddRange(BakeSession.Look.Slashes);
            _holder = Rig.Pastry(Spec.RecipeId == "macaron" ? "macaron_shells" : Spec.RecipeId, look.Encode(), 0f, _shelf, out _pastry);   // BAKES31: shells bake apart
            BenchRig.Fit(_holder, new Vector3(0f, 0.02f, 0f), 0.52f, 0.36f);
            _pastries = OvenTray.Lay(Rig, Spec.RecipeId, Spec.RecipeId == "macaron" ? "macaron_shells" : Spec.RecipeId, look.Encode(), _shelf, _holder, _pastry);   // POL33
            _door = place.ovenDoor;
            if (_door != null) _doorRest = _door.localRotation;
            _doorParts = _door != null ? _door.GetComponentsInChildren<Renderer>() : new Renderer[0];

            var bar = BenchRig.Image(Rig.Ui, "Bar", null, BenchRig.Cream, new Vector2(0f, 190f), new Vector2(BarW + 20f, 56f));
            // golden sits two thirds along (level 1 of 1.5)
            Color[] c = { new Color(0.96f, 0.90f, 0.72f), new Color(0.95f, 0.82f, 0.55f), new Color(0.93f, 0.72f, 0.36f), new Color(0.90f, 0.62f, 0.20f), new Color(0.70f, 0.43f, 0.14f), new Color(0.44f, 0.25f, 0.10f) };
            for (int i = 0; i < c.Length; i++) BenchRig.Image(Rig.Ui, "Shade", null, c[i], new Vector2((i - 2.5f) * BarW / 6f, 190f), new Vector2(BarW / 6f + 1f, 32f));
            _marker = BenchRig.Image(Rig.Ui, "Marker", BenchRig.Disc(), Color.white, new Vector2(-BarW * 0.5f, 232f), new Vector2(30f, 30f));
            _out = Rig.Button("out", Rig.Line("btn.take_out"), new Vector2(0f, 76f), new Vector2(280f, 112f), BenchRig.Gold);
            _again = Rig.Button("again", Rig.Line("btn.back_in"), new Vector2(-160f, 76f), new Vector2(260f, 112f), BenchRig.Gold);
            _keep = Rig.Button("keep", Rig.Line("btn.done"), new Vector2(160f, 76f), new Vector2(260f, 112f), BenchRig.Sage);
            _again.Show(false); _keep.Show(false);
            BenchSound.Oven();
        }

        void TakeOut()
        {
            if (!Model.InOven) return;
            Model.TakeOut(); _outFor = 0f;
            _out.Show(false);
            Rig.ShowHint(Model.Pale ? "oven.pale" : Model.Dark ? "oven.dark" : "oven.golden");
            if (Model.Pale) { FirstTry = false; _again.Show(true); _keep.Show(true); }
            BenchSound.Oven();
        }

        void Keep()
        {
            var look = BakeSession.Look;
            look.Bake = Mathf.RoundToInt(Model.Level * 100f);
            Finish(BenchStars.Bake(Model.Level), look.Encode());
        }

        protected override void OnButton(BenchButton b)
        {
            if (b == _out) TakeOut();
            else if (b == _keep) Keep();
            else if (b == _again) { Model.BackIn(); _again.Show(false); _keep.Show(false); _out.Show(true); Rig.HideHint(); BenchSound.Oven(); }
        }

        protected override void OnGesture(Grip grip)
        {
            // the gesture's bench point is no use for an upright door: the screen point is kept in Animate
            // a tap on the door, or a drag that starts on it
            if (grip == Grip.Began) _onDoor = DoorRect().Contains(_lastUnits);
            else if (grip == Grip.Ended) { if (_onDoor && Model.InOven) TakeOut(); _onDoor = false; }
            else if (grip == Grip.Cancelled) _onDoor = false;
        }

        Vector2 _lastUnits;

        protected override void Pointer(Vector2 screen) { _lastUnits = Rig.Units(screen); }

        /// <summary>The door on screen, never smaller than a big finger target.</summary>
        Rect DoorRect()
        {
            Vector3 at = _door != null ? _door.position : _shelf.position;
            Vector2 min = Rig.WorldToUnits(at), max = min;
            foreach (var r in _doorParts)
                {
                    Bounds bb = r.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 p = Rig.WorldToUnits(bb.center + Vector3.Scale(bb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                        min = Vector2.Min(min, p); max = Vector2.Max(max, p);
                    }
                }
            Vector2 centre = (min + max) * 0.5f, size = Vector2.Max(max - min, new Vector2(220f, 220f));
            return new Rect(centre - size * 0.5f, size);
        }

        protected override void Animate(float dt, Vector2 units)
        {
            bool wasGolden = Model.Level >= 0.999f;
            Model.Tick(dt);
            if (!wasGolden && Model.Level >= 0.999f && Model.InOven) { Rig.ShowHint("oven.golden"); BenchSound.Golden(); }
            if (Mathf.Abs(Model.Level - _shownBake) >= 0.02f || (Model.Level >= 1f && _shownBake < 1f))
            {
                _shownBake = Model.Level;
                OvenTray.SetBake(Rig.Meshes, _pastries, _shownBake);   // POL33
                _marker.rectTransform.anchoredPosition = new Vector2(-BarW * 0.5f + BarW * _shownBake / BakeModel.Deep, 232f);
            }
            _open = Mathf.MoveTowards(_open, Model.InOven ? 0f : 1f, Rig.Still ? 1f : dt * 3f);
            // the room's hinge is turned half round, so a positive turn brings the top toward her (Bake22Dress.Oven)
            if (_door != null) _door.localRotation = _doorRest * Quaternion.Euler(85f * _open, 0f, 0f);
            if (Rig.Place.cam != null)
            {
                // out of the oven the tray comes a little towards her
                Vector3 towards = Rig.Place.cam.transform.position - _shelf.position; towards.y = 0f;
                Vector3 home = Rig.Place.ovenShelf != null ? Rig.Place.ovenShelf.position : Rig.Root.position;
                _shelf.position = home + towards.normalized * (0.22f * _open);
            }
            if (!Model.InOven && !Model.Pale)
            {
                _outFor += dt;
                if (_outFor > 1.1f) Keep();
            }
        }

        protected override void Closing() { if (_door != null) _door.localRotation = _doorRest; }

        protected override bool Next(out Vector2 from, out Vector2 to)
        {
            from = to = Vector2.zero;
            if (!Model.InOven) { if (!Model.Pale) return false; from = to = _again.At; return true; }
            if (Model.Level < 0.85f) return false;   // nothing to do but watch
            from = to = DoorRect().center;
            return true;
        }
    }
}
