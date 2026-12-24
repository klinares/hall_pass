using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// CR1: a double tap must not spend twice. A card that is rebuilt after a press gets new buttons, so the button's own guard (ClickGuard) is gone;
    /// this one remembers the action instead of the button. Off with <see cref="On"/>.
    /// </summary>
    public static class TapGuard
    {
        public static bool On = true;
        public const float Window = 0.8f;
        static readonly Dictionary<string, float> s_Last = new Dictionary<string, float>();

        /// <summary>False when the same action was let through less than <see cref="Window"/> seconds before <paramref name="now"/>.</summary>
        public static bool Once(string key, float now)
        {
            if (!On) return true;
            float last;
            if (s_Last.TryGetValue(key, out last) && now >= last && now - last < Window) return false;
            s_Last[key] = now;
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() { s_Last.Clear(); }
    }
}
