using UnityEngine;

namespace WorldTour.World.Dog16
{
    /// <summary>DOG16A: the switch asset. It is in a player build ONLY when the build's word is on (Assets/Editor/BuildWebDog16.cs: Dog16Default, -dog16 on|off): the world build adds it to the preloaded assets for that build alone
    /// and takes it out after. It carries the one material the club door on the hub is drawn with; nothing else (the room, its data and its code-built people live in the scene bundle).</summary>
    public sealed class Dog16Set : ScriptableObject
    {
        public Material lotMaterial;
        void OnEnable() { if (!Application.isEditor) Dog16Switch.Use(true, lotMaterial); }
    }

    /// <summary>DOG16A: THE SWITCH as the player sees it. Off unless the build put <see cref="Dog16Set"/> in its preloaded assets: then none of the club code runs, no lot is built, no bundle is asked for and the save key is never written.</summary>
    public static class Dog16Switch
    {
        public static bool On { get; private set; }
        public static Material LotMaterial { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { On = false; LotMaterial = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Refind()
        {
            if (Application.isEditor) return;
            var all = Resources.FindObjectsOfTypeAll<Dog16Set>();
            if (all.Length > 0) { Use(true, all[0].lotMaterial); WorldTour.World.PlaceBundles.TransitionFirst = true; WorldTour.World.PlaceBundles.UnloadAfterScene = true; }
        }

        public static void Use(bool on, Material lot) { On = on; if (lot != null) LotMaterial = lot; }
    }
}
