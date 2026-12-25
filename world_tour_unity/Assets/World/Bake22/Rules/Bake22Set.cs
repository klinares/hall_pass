using UnityEngine;

namespace WorldTour.World.Bake22
{
    /// <summary>BAKE22: the switch asset. It is in a player build only when the build's word is on (Assets/Editor/BuildWebBake22.cs, -bake22 on|off): the world build adds it to the preloaded assets for that build alone.
    /// It carries what the hub needs without the room's bundle: the words and recipes file, the town's own people (already in the main build, so no added bytes) and one plain material.</summary>
    public sealed class Bake22Set : ScriptableObject
    {
        public TextAsset data;
        public GameObject[] people = new GameObject[0];
        public Material plain;
        [Tooltip("-bake22text on: the words were approved, so they show without [brackets].")]
        public bool text;
        void OnEnable() { if (!Application.isEditor) Bake22Switch.Use(true, this); }
    }
}
