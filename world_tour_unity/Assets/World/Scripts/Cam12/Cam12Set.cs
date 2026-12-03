using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// Phase 12 (CAM12): the switch asset for the closer play camera. It is in a player build ONLY when the build's Cam12 word is on: the world build adds it
    /// to the preloaded assets for that build alone (Assets/Editor/BuildWebCam12.cs, BuildWeb.Cam12Default, -cam12 on|off). Loaded at the player's start,
    /// it switches <see cref="Cam12"/> on. Never in the Editor. Without it nothing changes: FollowCamera behaves exactly as before.
    /// </summary>
    public sealed class Cam12Set : ScriptableObject
    {
        [Tooltip("Free text, shown in the build log.")]
        public string note = "closer play camera (phase 12, CAM12)";

        void OnEnable() { if (!Application.isEditor) Cam12.Use(this); }
    }
}
