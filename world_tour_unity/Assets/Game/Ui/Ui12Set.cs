using TMPro;
using UnityEngine;

namespace WorldTour.Game.Ui
{
    /// <summary>
    /// Phase 12 (UI12): the fonts of the new interface style (Varela Round for text, Lilita One for labels, buttons and numbers; both SIL OFL). The asset
    /// (Assets/Art/Ui12/Ui12Set.asset) is in a player build ONLY when the new interface is on: the world build adds it to the preloaded assets for that build
    /// alone (Assets/Editor/Ui12Builder.cs, BuildWeb.Ui12Default). Loaded at the player's start it switches <see cref="Ui12"/> on. Never in the Editor
    /// (play mode and the edit-mode tests keep today's UI unless a test calls <see cref="Ui12.Use"/>).
    /// </summary>
    public sealed class Ui12Set : ScriptableObject
    {
        [Tooltip("Body text: Varela Round.")] public TMP_FontAsset body;
        [Tooltip("Labels, buttons, numbers, names: Lilita One.")] public TMP_FontAsset bold;

        void OnEnable()
        {
            if (!Application.isEditor && body != null && bold != null) Ui12.Use(this);
        }
    }
}
