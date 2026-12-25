using System;
using UnityEngine;

namespace WorldTour.World.Bake22.Bench
{
    /// <summary>What every step shares: one pointer split between buttons and the bench, the idle demo, the hint, the single call of done, and cleaning up.</summary>
    public abstract class BenchStep : IBakeStep
    {
        public const float IdleDemoAfter = 5f;
        protected BenchRig Rig;
        protected StepSpec Spec;
        protected readonly Gesture Gesture = new Gesture();
        protected bool Hinted, FirstTry = true;
        /// <summary>Height of the plane her finger works on, metres above the bench.</summary>
        protected float Plane = 0.05f;

        Action<StepResult> _done;
        BenchButton _held;
        float _idle, _finish;
        bool _finishing, _demoNow;
        StepResult _result;
        Vector2 _benchPos;

        public bool Running { get { return Rig != null; } }

        /// <summary>The web test's view of the step: its kind and how far it is.</summary>
        public virtual string Probe() { return "kind=" + (Spec != null ? Spec.Kind.ToString() : "none"); }

        public void Begin(BakeBenchPlace place, StepSpec spec, Func<string, string> line, Action<StepResult> done)
        {
            Cancel();
            Spec = spec; _done = done;
            Hinted = false; FirstTry = true; _finishing = false; _demoNow = false; _idle = 0f; _held = null; Gesture.Abort();
            BakeSession.Enter(spec);
            Rig = new BenchRig(place, line);
            Rig.ForDogs(spec);   // BAKES31
            Application.focusChanged += OnFocus;
            Build();
            Rig.Worktop(spec.Kind);
            Rig.Header(spec.LineId);
        }

        public void Cancel()
        {
            if (Rig == null) return;
            Abort();
            Clear();
            _done = null;
        }

        void Clear()
        {
            Application.focusChanged -= OnFocus;
            Closing();
            Rig.Destroy();
            Rig = null;
        }

        void OnFocus(bool focused) { if (!focused) Abort(); }

        /// <summary>The window lost focus or the step is being cancelled: drop whatever her finger held.</summary>
        public void Abort()
        {
            if (Rig == null) return;
            bool had = _held != null; _held = null;
            if (Gesture.Abort()) { OnGesture(Grip.Cancelled); had = true; }
            if (had) Dropped();
        }

        public void Hint()
        {
            if (Rig == null || _finishing) return;
            Hinted = true; _demoNow = true;
            Rig.ShowHint(Spec.HintId);
            OnHint();
        }

        public void Tick(float dt, BakePointer pointer)
        {
            if (Rig == null) return;
            dt = Mathf.Clamp(dt, 0f, 0.1f);
            Rig.Resize();
            Rig.EaseCamera(View, dt);
            if (_finishing)
            {
                Rig.Guide(false, Vector2.zero, Vector2.zero, false, dt);
                _finish -= dt;
                if (_finish > 0f) return;
                var d = _done; var r = _result;
                _done = null;
                Clear();
                if (d != null) d(r);
                return;
            }
            if (pointer.Down || pointer.Pressed) { _idle = 0f; _demoNow = false; } else _idle += dt;

            Vector2 units = Rig.Units(pointer.Screen);
            Pointer(pointer.Screen);
            Vector2 p;
            if ((pointer.Down || pointer.Pressed || pointer.Released) && Rig.TryBench(pointer.Screen, Plane, out p)) _benchPos = p;

            if (_held != null)
            {
                if (!pointer.Down || pointer.Released) { var b = _held; _held = null; OnButtonUp(b, units); }
                else OnButtonHeld(_held, dt);
            }
            else
            {
                BenchButton b = pointer.Pressed && !Gesture.Active ? Rig.ButtonAt(units) : null;
                if (b != null) { _held = b; OnButton(b); }
                else
                {
                    Grip grip = Gesture.Feed(pointer.Down, pointer.Pressed, pointer.Released, _benchPos, dt);
                    if (grip != Grip.None) OnGesture(grip);
                }
            }
            if (_finishing || Rig == null) return;
            Animate(dt, units);

            Vector2 from, to;
            bool busy = pointer.Down;
            bool show = Next(out from, out to) && !busy;
            Rig.Guide(show, from, to, _demoNow || _idle >= IdleDemoAfter, dt);
        }

        protected void Finish(int quality, string look = null)
        {
            if (_finishing) return;
            _finishing = true;
            _finish = Rig.Still ? 0.25f : 0.8f;
            _result = new StepResult { Quality = Mathf.Clamp(quality, 1, 3), FirstTry = FirstTry, Hinted = Hinted, Look = look };
            for (int i = 0; i < Rig.Buttons.Count; i++) Rig.Buttons[i].Show(false);
            BenchSound.Pop();
            Rig.Puff(Rig.BenchToUnits(0f, 0.1f, 0f), 10);
        }

        protected virtual Transform View { get { return Rig.Place.benchView; } }
        protected abstract void Build();
        protected virtual void OnGesture(Grip grip) { }
        protected virtual void OnButton(BenchButton b) { }
        protected virtual void OnButtonHeld(BenchButton b, float dt) { }
        protected virtual void OnButtonUp(BenchButton b, Vector2 units) { }
        protected virtual void Dropped() { }
        protected virtual void Pointer(Vector2 screen) { }
        protected virtual void Animate(float dt, Vector2 pointerUnits) { }
        protected virtual void OnHint() { }
        /// <summary>Just before everything goes (done or cancel): put back anything of the room's that was moved.</summary>
        protected virtual void Closing() { }
        /// <summary>What to touch next, and where the demo finger goes (canvas units).</summary>
        protected abstract bool Next(out Vector2 from, out Vector2 to);
    }
}
