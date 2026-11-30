using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// Phase 12.2 (HUB12b): the wardrobe in the new neighborhood (scene Hub12 only). WorldShop sets out the old pink trunk beside the spawn in every place; here
    /// a new-look prop stands instead: a wooden wardrobe cart with a few outfits and hat boxes, and a steamer trunk beside it (built from boxes by Hub12Wiring,
    /// in the town's own wood, brass and cloth materials, so no new shader or texture). Hub12Wiring chose the spot (on open paving near the spawn, at least
    /// 2 m clear, never closing a way) and burnt the prop's footprint into the walk mask. <see cref="template"/> is an inactive child; WorldShop asks
    /// <see cref="Current"/> for a copy at <see cref="Spot"/> (so it can destroy it like the old trunk). In every other place Current is null and WorldShop
    /// builds the old trunk as before.
    /// </summary>
    public sealed class Hub12Wardrobe : MonoBehaviour
    {
        [Tooltip("The new-look prop (kept inactive; WorldShop gets a copy).")]
        public GameObject template;

        /// <summary>The wardrobe of the open place, or null (every place but Hub12).</summary>
        public static Hub12Wardrobe Current { get; private set; }

        void OnEnable() { if (template != null) Current = this; }
        void OnDisable() { if (Current == this) Current = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; }

        /// <summary>Where the wardrobe stands (the ground point WorldShop measures "near" from; the front faces the camera, -z).</summary>
        public Vector3 Spot { get { return transform.position; } }

        /// <summary>A live copy of the prop at the spot, named like the old trunk.</summary>
        public GameObject Build()
        {
            if (template == null) return null;
            GameObject g = Instantiate(template, transform.position, transform.rotation);
            g.name = "WardrobeTrunk";
            g.SetActive(true);
            return g;
        }
    }
}
