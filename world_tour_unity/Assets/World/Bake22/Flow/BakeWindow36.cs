using UnityEngine;

namespace WorldTour.World.Bake22
{
    /// <summary>POL36: her pastries in the street window were very small from the pavement. The window now shows her newest four (was six), each in a wider place and
    /// larger, inside the same stretch of window. What is saved is not changed. Fewer draws in town when she has five or six bakes. Big = false: as before.</summary>
    public static class BakeWindow36
    {
        public static bool Big = true;
        public const int BigSlots = 4;
        public const float BigFirstX = -2.2f, BigSlot = 1.1f, BigWidth = 0.98f, BigDepth = 0.58f, BigShelfZ = 0.31f;

        public static int Slots { get { return Big ? BigSlots : BakeSave.WindowMax; } }
        public static int Count(int have) { return Mathf.Min(have, Slots); }
        public static float Width { get { return Big ? BigWidth : BakeWindow.Width; } }
        public static float Depth { get { return Big ? BigDepth : BakeWindow.Depth; } }
        public static float ShelfZ { get { return Big ? BigShelfZ : BakeWindow.ShelfZ; } }
        /// <summary>Slot i (0 = newest, at the door side), metres from the building's x.</summary>
        public static float X(int i) { return Big ? BigFirstX + (BigSlots - 1 - i) * BigSlot : BakeWindow.FirstX + (BakeSave.WindowMax - 1 - i) * BakeWindow.Slot; }
        public static float ShelfMid { get { return (X(0) + X(Slots - 1)) * 0.5f; } }
        public static float ShelfLength { get { return Slots * (Big ? BigSlot : BakeWindow.Slot); } }
    }
}
