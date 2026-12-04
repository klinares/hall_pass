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

        /// <summary>One scene's map of where the lens must not go: a bit per ground cell, set where a wall stands at lens height (made by Cam12ClearBuilder in the Editor).</summary>
        [System.Serializable]
        public sealed class ClearGrid
        {
            public string scene;
            public float x0, z0, cell = 0.5f;
            public int w, h;
            public byte[] bits = new byte[0];

            public bool Solid(float x, float z)
            {
                int i = Mathf.FloorToInt((x - x0) / cell), j = Mathf.FloorToInt((z - z0) / cell);
                if (i < 0 || j < 0 || i >= w || j >= h) return false;
                int n = i + j * w;
                return (bits[n >> 3] & (1 << (n & 7))) != 0;
            }
        }

        [Tooltip("Transparent twins of the wardrobe trunk and rack materials (so they fade like the town's props).")]
        public FadeBank trunkBank;

        [Tooltip("Per scene: the cells with a wall at lens height (Cam12ClearBuilder).")]
        public ClearGrid[] grids = new ClearGrid[0];

        public ClearGrid GridFor(string scene)
        {
            for (int i = 0; i < grids.Length; i++) if (grids[i] != null && grids[i].scene == scene) return grids[i];
            return null;
        }

        void OnEnable() { if (!Application.isEditor) Cam12.Use(this); }
    }
}
