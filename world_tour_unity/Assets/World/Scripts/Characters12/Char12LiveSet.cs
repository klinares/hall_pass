using UnityEngine;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12 (LIVE12): what the live game needs to put the new characters on the player's Star and her dog in every scene (Rest12_Human, Rest12_Riff,
    /// Char12.mat, the 1.50 m Star's numbers). The asset (Assets/World/Art12/Characters/Char12Live.asset) is in a player build ONLY when the new characters
    /// are on: the world build adds it to the preloaded assets for that build alone (Assets/Editor/BuildWebChar12.cs, BuildWeb.Char12Default). Loaded at the
    /// player's start, it switches <see cref="Char12Live"/> on. Never in the Editor (play mode keeps the scene as it is).
    /// </summary>
    public sealed class Char12LiveSet : ScriptableObject
    {
        public Rest12 human, dog;
        public Material material;
        [Tooltip("The click marker's width for the 1.50 m Star (PlayerController.markerSize; the chibi's is 0.7).")]
        public float markerSize = 0.55f;
        [Tooltip("How far behind her Bellatrix follows (DogFollower.followDistance; the chibi's dog 1.7).")]
        public float dogFollow = 1.45f;
        [Tooltip("12.3 polish (POLA): the adult bodies the venues' crew (Crew_1..Crew_3) are dressed in, in turn. Empty = the crew keep their old rigs.")]
        public Rest12[] crew = new Rest12[0];

        void OnEnable()
        {
            if (!Application.isEditor && human != null && dog != null && material != null) Char12Live.Use(this);
        }
    }
}
