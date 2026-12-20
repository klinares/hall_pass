using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// Stage 21 (IPAD2): the "iPad" memory profile. On a touch tablet (iPad Safari) the game starts in Lite and keeps the memory low: a smaller texture cap, fewer crowd
    /// figures, the Brasswick bundle loaded only while she is there and fully unloaded on leaving. Desktop never selects it.
    /// The page answers whether the device looks like an iPad (see ipad.jslib); the URL can force it for tests: ipad=on or ipad=off. heapbar=on (iPad profile only) shows a
    /// tiny digits-only heap figure so the owner can read the heap on a real iPad.
    /// </summary>
    public static class IpadProfile
    {
        /// <summary>True while the iPad profile is in effect.</summary>
        public static bool On;
        /// <summary>The reason it is on or off (logged): "device", "url on", "url off", "desktop".</summary>
        public static string Why = "desktop";
        /// <summary>Texture quality cap on the iPad profile (QualitySettings.globalTextureMipmapLimit): 1 halves each side, 2 quarters it.</summary>
        public const int TextureLimit = 2;
        /// <summary>The share of venue crowd figures the iPad profile keeps (Lite keeps 0.5). Ambient walkers and Brasswick's people stay as Lite has them (dog owners and the sticker hunt need them).</summary>
        public const float CrowdFraction = 0.35f;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int WT_IpadHint();
        [DllImport("__Internal")] static extern int WT_HeapBarShow();
        static bool Hint() { try { return WT_IpadHint() == 1; } catch (Exception) { return false; } }
        static void ShowBar() { try { WT_HeapBarShow(); } catch (Exception) { } }
#else
        static bool Hint() { return false; }
        static void ShowBar() { }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { On = false; Why = "desktop"; s_Inited = false; }

        static bool s_Inited;

        /// <summary>The plain rule: the URL value (on, off, or null) wins; else the device hint.</summary>
        public static bool Decide(string urlValue, bool deviceLooksLikeIpad, out string why)
        {
            if (string.Equals(urlValue, "on", StringComparison.OrdinalIgnoreCase) || urlValue == "1") { why = "url on"; return true; }
            if (string.Equals(urlValue, "off", StringComparison.OrdinalIgnoreCase) || urlValue == "0") { why = "url off"; return false; }
            why = deviceLooksLikeIpad ? "device" : "desktop";
            return deviceLooksLikeIpad;
        }

        /// <summary>The value of a URL query key, or null.</summary>
        public static string Query(string url, string key)
        {
            if (string.IsNullOrEmpty(url)) return null;
            int q = url.IndexOf('?');
            if (q < 0) return null;
            foreach (string part in url.Substring(q + 1).Split('&', '#'))
            {
                int eq = part.IndexOf('=');
                string k = eq < 0 ? part : part.Substring(0, eq);
                if (string.Equals(k, key, StringComparison.OrdinalIgnoreCase)) return eq < 0 ? "" : Uri.UnescapeDataString(part.Substring(eq + 1));
            }
            return null;
        }

        /// <summary>Decides once per session (GfxRunner, before the graphics level). Safe to call again.</summary>
        public static void Init(string url)
        {
            if (s_Inited) return;
            s_Inited = true;
            string over = Query(url, "ipad");
            string why;
            On = Decide(over, over == null && Hint(), out why);   // the page is only asked when the URL says nothing
            Why = why;
            Debug.Log("WT_IPAD_PROFILE on=" + (On ? 1 : 0) + " why=" + why);
            if (On && string.Equals(Query(url, "heapbar"), "on", StringComparison.OrdinalIgnoreCase)) ShowBar();
        }
    }
}
