using UnityEngine;
using UnityEngine.UI;

namespace WorldTour.Game.Show
{
    /// <summary>
    /// BUILD36: something in a song that may be drawn taller when the docked panel has room to spare (the keypad and the answer box, the choice buttons).
    /// <see cref="CompactFit"/> shares the spare height between all of them; with no room to spare they stay at their old sizes.
    /// </summary>
    public interface IRoomy
    {
        /// <summary>How many layout units taller the column gets at <see cref="Grown"/> = 1.</summary>
        float Range { get; }
        /// <summary>0 = the old size, 1 = the largest.</summary>
        float Grown { get; }
        void Grow(float t);
    }

    /// <summary>A button with a LayoutElement of a fixed height (a subject question's choices).</summary>
    public sealed class RoomyHeight : MonoBehaviour, IRoomy
    {
        public const float Extra = 22f;
        /// <summary>False for the second button of a row: a row grows the column once.</summary>
        public bool Counts = true;
        LayoutElement _le;
        float _base, _t;

        public float Range { get { return Counts ? Extra : 0f; } }
        public float Grown { get { return _t; } }

        public void Grow(float t)
        {
            if (_le == null) { _le = GetComponent<LayoutElement>(); if (_le == null) return; _base = _le.preferredHeight; }
            _t = t;
            _le.preferredHeight = _le.minHeight = _base + Extra * t;
        }
    }
}
