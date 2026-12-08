using UnityEngine;

namespace WorldTour.World.Dogs125
{
    /// <summary>
    /// Stage 12.5 (DOGS): the switch asset. It is in a player build ONLY when the build's word is on (Assets/Editor/BuildWebDogs125.cs: Dogs125Default, -dogs125 on|off): the world build adds it to the preloaded
    /// assets for that build alone. Loaded at the player's start it switches <see cref="Dogs125Switch"/> on. It carries nothing else: the dogs are built in code and drawn with the characters' own material.
    /// Never in the Editor (the edit-mode tests call <see cref="Dogs125Switch.Use"/>).
    /// </summary>
    public sealed class Dogs125Set : ScriptableObject
    {
        [Tooltip("Free text, shown in the build log.")]
        public string note = "stage 12.5 dogs (DOGS)";

        void OnEnable() { if (!Application.isEditor) Dogs125Switch.Use(true); }
    }
}
