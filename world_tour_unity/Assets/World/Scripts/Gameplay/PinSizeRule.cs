using UnityEngine;

namespace WorldTour.World.Gameplay
{
    /// <summary>POL34: the town draws its prompt pins at 0.72, about 13 units of type: small to read and to tap at on a tablet. On a touch device they are never
    /// smaller than <see cref="TouchFloor"/>. Desktop is as before. Off: <see cref="On"/> = false.</summary>
    public static class PinSizeRule
    {
        public static bool On = true;
        public const float TouchFloor = 0.92f;
        public static float Scale(float place, bool touch) { return On && touch ? Mathf.Max(place, TouchFloor) : place; }
    }
}
