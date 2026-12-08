using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Stickers125
{
    /// <summary>
    /// Stage 12.5 (STICKERS): THE SWITCH, as the player sees it. Off unless the build put <see cref="Stickers125Set"/> in its preloaded assets (BuildWeb Stickers125Default, -stickers125 on|off), so with the word
    /// "off" none of the sticker code ever runs, the data file is never read, and the game is exactly today's. Also the art lookup (<see cref="Art"/>) the decals and the journal use.
    /// </summary>
    public static class Stickers125Switch
    {
        public static bool On { get; private set; }
        public static Stickers125Set Set { get; private set; }
        static Dictionary<string, Sprite> s_ByName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { On = false; Set = null; s_ByName = null; }

        /// <summary>The set asset's OnEnable can run before the registration reset above, so once more before the first scene: a set found in memory means on (player only).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Refind()
        {
            if (Application.isEditor) return;
            Stickers125Set[] all = Resources.FindObjectsOfTypeAll<Stickers125Set>();
            if (all.Length > 0) Use(true, all[0]);
        }

        /// <summary>The set asset's OnEnable (player builds only) and the edit-mode tests.</summary>
        public static void Use(bool on, Stickers125Set set = null) { On = on; Set = on ? set : null; s_ByName = null; }

        /// <summary>The sticker sprite of a design id ("stk125_coffee_cup"), or null (no set, or no such design).</summary>
        public static Sprite Art(string design)
        {
            if (Set == null || string.IsNullOrEmpty(design)) return null;
            if (s_ByName == null)
            {
                s_ByName = new Dictionary<string, Sprite>();
                foreach (Sprite s in Set.sprites) if (s != null) s_ByName[s.name] = s;
            }
            Sprite r;
            return s_ByName.TryGetValue(design, out r) ? r : null;
        }
    }
}
