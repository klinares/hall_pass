using UnityEngine;

namespace WorldTour.World.Bake22
{
    /// <summary>BAKE22: one finger or the left button into <see cref="BakePointer"/>, with no engine input here so it can be tested. A press that began on a control of the screen is never passed on.
    /// A tap that was down and up inside one frame is given as two frames: down, then released.</summary>
    public sealed class BakePointerFeed
    {
        bool _down, _blocked, _owed;
        Vector2 _at;

        public void Reset() { _down = false; _blocked = false; _owed = false; }

        /// <summary><paramref name="held"/>: the finger or button is down now; <paramref name="began"/>: it went down this frame; <paramref name="onUi"/>: what is under it takes the press itself.</summary>
        public BakePointer Step(bool held, bool began, Vector2 screen, bool onUi)
        {
            var p = new BakePointer();
            if (_owed) { _owed = false; _down = false; p.Released = true; p.Screen = _at; return p; }
            if (_blocked) { if (!held) _blocked = false; p.Screen = screen; return p; }
            if (!_down)
            {
                if (!began && !held) { p.Screen = screen; return p; }
                if (!began) { p.Screen = screen; return p; }   // held over from before the bench (the tap that opened it)
                if (onUi) { _blocked = held; p.Screen = screen; return p; }
                _down = true; _owed = !held;
                p.Pressed = true; p.Down = true; _at = screen; p.Screen = screen; return p;
            }
            if (held && !began) { p.Down = true; _at = screen; p.Screen = screen; return p; }
            _down = false; p.Released = true; p.Screen = held ? _at : screen;
            return p;
        }

        /// <summary>The window lost focus or a card opened: what was held is let go, once.</summary>
        public BakePointer LetGo()
        {
            var p = new BakePointer { Screen = _at, Released = _down };
            _down = false; _owed = false; _blocked = true;
            return p;
        }
    }
}
