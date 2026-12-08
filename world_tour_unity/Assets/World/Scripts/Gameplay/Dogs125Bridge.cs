using System;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Stage 12.5 (DOGS): the one seam between WorldGame (WorldTour.World.Gameplay) and the dog code (WorldTour.World.Dogs125, which references Gameplay). The dog code sets <see cref="TestHook"/> when it
    /// starts; <c>WorldGame.TestDogs125</c> calls <see cref="Test"/>. Nothing else crosses. Null until the dog code has started (and always null with the switch off).
    /// </summary>
    public static class Dogs125Bridge
    {
        /// <summary>Runs one test command: "where", "pet:&lt;n&gt;", "reset" (and "sheet", "tp:&lt;place&gt;" for shots).</summary>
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
