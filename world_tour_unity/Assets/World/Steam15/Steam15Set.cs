using UnityEngine;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// Marker asset: while it is in the preloaded assets the steampunk place is switched on. 15D box 1: it also carries what the runtime-built town needs that the scene bundle must not hold
    /// (the bundle is at its size limit): the town's own character prefabs the townspeople are re-dressed from, one plain material for the stall and the cart, and the TEXT switch's build value.
    /// </summary>
    public sealed class Steam15Set : ScriptableObject
    {
        [Tooltip("15D: the town's Folk12_* and Crew12_* prefabs (already in the main build for the neighborhood); the townspeople of Brasswick are copies, re-dressed at run time.")]
        public GameObject[] people = new GameObject[0];
        [Tooltip("15D: a plain URP Lit material (tinted per object with a property block) for the cart, the stall and the noticeboard.")]
        public Material plain;
        [Tooltip("15D: the text switch as the build put it (-steam15text on): the townspeople's lines, the Outfitters stall and the noticeboard. Off = none of that text exists in the game.")]
        public bool text;
        [Tooltip("15D: the TOWN switch as the build put it (-steam15town on): the townspeople, the dogs and the ten floor stickers of Brasswick. Off = the place is as it was before 15D.")]
        public bool town;

        void OnEnable() { Steam15Switch.On = true; }
    }
}
