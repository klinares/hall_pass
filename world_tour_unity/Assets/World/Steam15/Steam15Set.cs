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
        [Tooltip("15D box 2 (STEAM15L): the GEAR WORKS switch as the build put it (-steam15gear on): the machine, its lectern and its questions in the factory yard of Brasswick. Off = nothing of it exists.")]
        public bool gear;
        [Tooltip("15D box 2 (STEAM15L): the Gear Works questions (Assets/World/Steam15/Data/steam15_gear.json), put here by the build; read only while the gear switch is on.")]
        public TextAsset gearData;
        [Tooltip("15D box 3 (STEAM15M3): the STATION DISPATCHER switch as the build put it (-steam15dispatch on): the desk, clock and board on the station platform of Brasswick. Off = nothing of it exists.")]
        public bool dispatch;
        [Tooltip("15D box 3 (STEAM15M3): the Station Dispatcher questions (Assets/World/Steam15/Data/steam15_dispatch.json), put here by the build; read only while the dispatch switch is on.")]
        public TextAsset dispatchData;
        [Tooltip("15D box 4 (STEAM15M4): the AIRSHIP RUN switch as the build put it (-steam15airship on): the chart board and the airship on the dock of Brasswick. Off = nothing of it exists.")]
        public bool airship;
        [Tooltip("15D box 4 (STEAM15M4): the Airship Run questions (Assets/World/Steam15/Data/steam15_airship.json), put here by the build; read only while the airship switch is on.")]
        public TextAsset airshipData;

        void OnEnable() { Steam15Switch.On = true; }
    }
}
