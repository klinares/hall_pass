using UnityEngine;
using WorldTour.Game.Ui;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// UI36: the walking hint comes back when she has stood still for a long while, and goes again as soon as she walks. Keyboard only (the hint names the arrow
    /// keys). The first-visit showing is WorldGame's own and unchanged.
    /// </summary>
    public sealed class HintRest36
    {
        public const float StillSeconds = 25f, Moved = 0.8f, Gap = 0.5f, FadeSeconds = 0.2f;

        Vector3 _from;
        float _since, _last = -100f;
        bool _showing;

        public bool Showing { get { return _showing; } }

        /// <summary>Pure: should the hint be up? <paramref name="busy"/>: WorldGame's own hint is showing. A gap in the calls (a card, a talk, a gig) starts the wait afresh.</summary>
        public bool Step(float now, Vector3 pos, bool busy)
        {
            Vector3 d = pos - _from; d.y = 0f;
            if (busy || now - _last > Gap || d.magnitude > Moved) { _from = pos; _since = now; _showing = false; }
            _last = now;
            if (!busy && now - _since >= StillSeconds) _showing = true;
            return _showing;
        }

        /// <summary>Called every free frame by WorldGame.</summary>
        public void Tick(WorldUi ui, Vector3 pos, bool busy, string hint, bool touch)
        {
            Ui36.NoShadow = LiteLevel.On;
            if (ui == null || !Ui36.HintBar) return;
            bool was = _showing;
            bool now = Step(Time.time, pos, busy) && !touch;
            if (now)
            {
                float a = WorldTour.Game.Prefs.GameSettings.ReducedMotion ? 1f : Mathf.Clamp01((Time.time - _since - StillSeconds) / FadeSeconds);
                if (a < 1f || !ui.HintShown) ui.ShowHint(hint, a);
            }
            else if (was && !busy) ui.HideHint();
        }
    }
}
