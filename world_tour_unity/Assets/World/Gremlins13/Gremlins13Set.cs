using UnityEngine;

namespace WorldTour.World.Gremlins13
{
    /// <summary>
    /// Stage 13 (BATTLE13): the switch asset. It is in a player build ONLY when the build's word is on: the world build adds it to the preloaded assets for that build alone
    /// (Assets/Editor/BuildWebGremlins13.cs, BuildWeb.Gremlins13Default, -gremlins13 on|off). Loaded at the player's start it switches <see cref="Gremlins13Switch"/> on. Never in the Editor.
    /// </summary>
    public sealed class Gremlins13Set : ScriptableObject
    {
        [Tooltip("Free text, shown in the build log.")]
        public string note = "stage 13 gremlin battles everywhere (BATTLE13)";

        void OnEnable() { if (!Application.isEditor) Gremlins13Switch.Use(true); }
    }
}
