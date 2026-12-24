using System;
using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// ART-J: the first view of the hub. From PlayerSpawn the lens sat just behind a parked bike, which filled the bottom of the picture. She starts a little further
    /// up the street instead (a saved spot still wins). Off: <see cref="On"/> = false. The scene's PlayerSpawn is not moved.
    /// </summary>
    public static class HubStart
    {
        public static bool On = true;
        /// <summary>Metres north (+z, away from the lens) of PlayerSpawn.</summary>
        public const float North = 2.0f;

        /// <summary>Where she starts in the hub: PlayerSpawn moved north, unless that spot is inside something.</summary>
        public static Vector3 Spot(Vector3 spawn, Func<Vector3, bool> blocked)
        {
            if (!On) return spawn;
            Vector3 p = spawn + Vector3.forward * North;
            return blocked != null && blocked(p) ? spawn : p;
        }
    }
}
