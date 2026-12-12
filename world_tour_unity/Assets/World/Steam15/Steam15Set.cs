using UnityEngine;

namespace WorldTour.World.Steam15
{
    /// <summary>Marker asset: while it is in the preloaded assets the steampunk place is switched on.</summary>
    public sealed class Steam15Set : ScriptableObject
    {
        void OnEnable() { Steam15Switch.On = true; }
    }
}
