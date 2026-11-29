using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// Phase 11A: a keep-out box placed in a scene by a builder. <see cref="KeepOutZone"/> shares Obstacle.cs, so it cannot be saved in a scene (the web build reads
    /// such a level as corrupted); this one-class file can, and adds the zone when the scene loads. The box is the transform's x and z scale.
    /// </summary>
    public class KeepOutBox : MonoBehaviour
    {
        void Awake() { if (GetComponent<KeepOutZone>() == null) gameObject.AddComponent<KeepOutZone>(); }
    }
}
