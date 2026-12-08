using System;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Stage 12.5 (STICKERS): the one seam between WorldGame (WorldTour.World.Gameplay) and the sticker code (WorldTour.World.Stickers125, which references Gameplay). The sticker code sets <see cref="TestHook"/> when it
    /// starts; <c>WorldGame.TestStick125</c> calls <see cref="Test"/>. Nothing else crosses. Null until the sticker code has started (and always null with the switch off).
    /// </summary>
    public static class Stick125Bridge
    {
        /// <summary>Runs one test command ("reset", "where", "find:coffee:3", "vis", "stand:3").</summary>
        public static Func<string, bool> TestHook;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { TestHook = null; }

        public static bool Test(string cmd)
        {
            Func<string, bool> h = TestHook;
            return h != null && h(cmd ?? "");
        }
    }
}
