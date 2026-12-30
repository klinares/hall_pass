using UnityEngine;

namespace WorldTour.World.Graphics
{
    /// <summary>PARK39: the soft ground shade is one extra draw, so it is shown in Pretty and Fast and not in Lite.</summary>
    [DisallowMultipleComponent]
    public sealed class Park39Shade : MonoBehaviour
    {
        void OnEnable() { GfxQuality.Changed += Apply; Apply(); }
        void OnDisable() { GfxQuality.Changed -= Apply; }
        void Apply()
        {
            var r = GetComponent<Renderer>();
            if (r != null) r.enabled = !GfxQuality.Lite;
        }
    }
}
