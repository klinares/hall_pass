using UnityEngine;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Stage 12.5 (STREETB): marks the second store front of a venue street (the wardrobe stall). A plain data component so the street scene can keep it; the
    /// run-time part is <see cref="Street125Stall"/>. The object's position is the stall's counter; a child "Stand" is where she stops in front of it.
    /// </summary>
    public sealed class Street125StallMark : MonoBehaviour
    {
        [Tooltip("The words on the stall's pin, for example BAND MERCH.")]
        public string label = "wardrobe";
    }
}
