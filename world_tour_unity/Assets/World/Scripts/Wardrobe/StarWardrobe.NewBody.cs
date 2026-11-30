namespace WorldTour.World.Wardrobe
{
    public sealed partial class StarWardrobe
    {
        /// <summary>
        /// Phase 12 (LIVE12): the body that draws her instead of the old rig's parts, when the new characters are on (set by Char12Dresser); null = the old rig.
        /// Every look still goes through <see cref="Apply(WorldTour.Core.Meta.AvatarLook)"/> here; the new body follows <see cref="AppliedAvatar"/>.
        /// </summary>
        public IStarBody NewBody { get; set; }

        /// <summary>The name of the new body's renderer object (Char12Body's "Body12"): never one of her old parts, whatever order things were made in.</summary>
        public const string NewBodyName = "Body12";
    }
}
