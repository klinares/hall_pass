using UnityEngine;
using WorldTour.Core.Meta;

namespace WorldTour.World.Wardrobe
{
    /// <summary>
    /// Phase 12 (LIVE12): the one adapter between the live wardrobe and a body that replaces the old rig's look (the 12.1 Char12Body, put on by Char12Dresser
    /// when the new characters are on). The old rig stays and keeps working (StarWardrobe still applies every look and holds the guitar state); its renderers
    /// are hidden, and whatever reads what she looks like (the catalogue sweep's checks) asks this instead. Null on <see cref="StarWardrobe.NewBody"/> = the old rig draws her.
    /// </summary>
    public interface IStarBody
    {
        /// <summary>The renderer that draws her now (one skinned mesh: body, clothes, hair, items).</summary>
        Renderer BodyRenderer { get; }
        /// <summary>True when the last look asked for is built (nothing waiting).</summary>
        bool BodyBuilt { get; }
        /// <summary>The look the body was last built with (null before the first build).</summary>
        AvatarLook BodyLook { get; }
    }
}
