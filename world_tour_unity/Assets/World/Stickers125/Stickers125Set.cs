using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Stickers125
{
    /// <summary>
    /// Stage 12.5 (STICKERS): the switch asset. It is in a player build ONLY when the build's word is on (Assets/Editor/BuildWebStickers125.cs: Stickers125Default, -stickers125 on|off): the world build adds it to the
    /// preloaded assets for that build alone. It also holds the sticker art (the 90 designs, 104 px sprites) and the decal material, so a build with the word off carries none of it. Loaded at the player's start it
    /// switches <see cref="Stickers125Switch"/> on. Never in the Editor (the editor tests call <see cref="Stickers125Switch.Use"/>).
    /// </summary>
    public sealed class Stickers125Set : ScriptableObject
    {
        [Tooltip("Free text, shown in the build log.")]
        public string note = "stage 12.5 hidden stickers and the sticker book (STICKERS)";
        [Tooltip("The sticker sprites by name (stk125_<theme>_<name>), filled by Stickers125Setup.")]
        public List<Sprite> sprites = new List<Sprite>();
        [Tooltip("Unlit transparent material for the decals (URP Unlit, alpha blend).")]
        public Material decal;

        void OnEnable() { if (!Application.isEditor) Stickers125Switch.Use(true, this); }
    }
}
