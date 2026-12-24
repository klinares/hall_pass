using UnityEngine;
using WorldTour.Game;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// CR1: the page calls this (SendMessage("PageFlush","FlushFromPage")) the moment it is hidden or closed. iPad Safari stops the game's loop then and may drop the tab,
    /// so anything still waiting (the notebook's 3 second autosave, the show's half second throttle, where she stands) is written at once. Off with <see cref="On"/>.
    /// </summary>
    public sealed class PageFlush : MonoBehaviour
    {
        public static bool On = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Make()
        {
            if (!On || FindFirstObjectByType<PageFlush>() != null) return;
            var go = new GameObject("PageFlush");
            DontDestroyOnLoad(go);
            go.AddComponent<PageFlush>();
        }

        [UnityEngine.Scripting.Preserve]
        public void FlushFromPage()
        {
            if (!On) return;
            NotebookScreen note = FindFirstObjectByType<NotebookScreen>();
            if (note != null && note.Open) note.SaveNow("hide");
            // her spot is written only while she can walk; during a travel or a card the save keeps what it already holds
            WorldGame game = WorldGame.Instance;
            if (game != null && game.IsFree) game.FlushWorld();
            else if (Boot.Store != null) Boot.Store.Save();
        }
    }
}
