using UnityEngine;

namespace WorldTour.World.Gremlins
{
    /// <summary>What the hunt should show for a save and a setting (<see cref="Gremlin12Rules.PlanFor"/>).</summary>
    public struct Gremlin12Plan
    {
        /// <summary>Bits of the gremlins to spawn (bit n-1 = gremlin n): the ornaments that are not back yet.</summary>
        public int Spawn;
        /// <summary>Bits of the tree sections that are lit (63 = fully lit).</summary>
        public int Lit;
        /// <summary>"" when the hunt is on, else "season" or "setting" (the WT_GREM off reason); "done" when all six are back (no gremlins, lit tree).</summary>
        public string Off;
    }

    /// <summary>
    /// Stage 12X gremlins (GREMCODE): the plain rules of the ornament thieves, no scene and no save in here. Six gremlins, each with one ornament (ornament n lights tree section n);
    /// three hits finish a gremlin; a right answer on the first try hits one step harder than a hinted or late one (both still hit); a miss costs nothing.
    /// </summary>
    public static class Gremlin12Rules
    {
        public const int Count = 6;
        /// <summary>The bitmask with every ornament back.</summary>
        public const int FullMask = 63;
        /// <summary>Hits that finish one gremlin.</summary>
        public const int Hits = 3;
        /// <summary>A first-try hit is this many hit-steps; a hinted or late hit is <see cref="LateSteps"/>. The difference is one step.</summary>
        public const int FirstSteps = 2, LateSteps = 1;
        /// <summary>Coins a gremlin drops with its ornament (once per ornament).</summary>
        public const int DropCoins = 10;

        /// <summary>Hit steps of a right answer: first try (no wrong try, no hint) 2, anything else 1. Every right answer hits.</summary>
        public static int Steps(bool firstTry) { return firstTry ? FirstSteps : LateSteps; }

        /// <summary>The strength passed to the gremlin's Hit(): steps over the biggest, so a first-try hit is 1.0 and a hinted or late one 0.5.</summary>
        public static float Strength(bool firstTry) { return Steps(firstTry) / (float)FirstSteps; }

        /// <summary>Hits left after one more right answer (never below 0).</summary>
        public static int HitsLeft(int left) { return left > 0 ? left - 1 : 0; }

        public static bool IsFinished(int hitsLeft) { return hitsLeft <= 0; }

        // ---------- the mask ----------

        public static bool Has(int mask, int n) { return n >= 1 && n <= Count && (mask & (1 << (n - 1))) != 0; }
        public static int With(int mask, int n) { return n >= 1 && n <= Count ? (mask | (1 << (n - 1))) & FullMask : mask & FullMask; }
        public static bool IsComplete(int mask) { return (mask & FullMask) == FullMask; }

        public static int Returned(int mask)
        {
            int c = 0;
            for (int n = 1; n <= Count; n++) if (Has(mask, n)) c++;
            return c;
        }

        /// <summary>The nearest gremlin the player has not met yet that is hiding: the lowest hidden n at or after <paramref name="from"/>, wrapping; 0 when none.</summary>
        public static int NextHidden(int mask, int from)
        {
            for (int i = 0; i < Count; i++)
            {
                int n = (from - 1 + i) % Count + 1;
                if (!Has(mask, n)) return n;
            }
            return 0;
        }

        /// <summary>
        /// What the hunt shows: the season off, the setting off, or all six back means no gremlins and a fully lit tree (exactly the 12X.1 look); else one gremlin
        /// for every ornament that is not back, and the tree lit for the ones that are.
        /// </summary>
        public static Gremlin12Plan PlanFor(bool seasonActive, bool settingOff, int mask, bool star)
        {
            mask &= FullMask;
            if (!seasonActive) return new Gremlin12Plan { Spawn = 0, Lit = FullMask, Off = "season" };
            if (settingOff) return new Gremlin12Plan { Spawn = 0, Lit = FullMask, Off = "setting" };
            if (star || IsComplete(mask)) return new Gremlin12Plan { Spawn = 0, Lit = FullMask, Off = "done" };
            return new Gremlin12Plan { Spawn = FullMask & ~mask, Lit = mask, Off = "" };
        }

        // ---------- the six ----------

        /// <summary>One color for each gremlin (the Gremlin12Look.Color property), in order.</summary>
        public static readonly Color[] Colors =
        {
            new Color(0.93f, 0.36f, 0.42f), new Color(0.30f, 0.78f, 0.72f), new Color(0.98f, 0.76f, 0.25f),
            new Color(0.52f, 0.55f, 0.95f), new Color(0.55f, 0.84f, 0.38f), new Color(0.94f, 0.55f, 0.82f),
        };

        public static Color ColorOf(int n) { return Colors[Mathf.Clamp(n, 1, Count) - 1]; }

        /// <summary>The art worker's own palette color for gremlin n (their six: teal, pink, lime, orange, violet, yellow).</summary>
        public static Color PaletteColor(int n, Color[] palette) { return palette != null && palette.Length >= Count ? palette[Mathf.Clamp(n, 1, Count) - 1] : ColorOf(n); }

        /// <summary>Where each gremlin hides when the art's marker <c>Xmas12_GremlinSpot_n</c> is not found (x, z on the hub). A walkable nudge is applied at spawn.</summary>
        public static readonly Vector2[] FallbackSpots =
        {
            new Vector2(-31.5f, -7.5f), new Vector2(-16.5f, -3.8f), new Vector2(-39.0f, -3.2f),
            new Vector2(22.0f, 6.0f), new Vector2(-27.0f, -11.0f), new Vector2(-38.5f, -15.5f),
        };

        public static string SpotName(int n) { return "Xmas12_GremlinSpot_" + n; }
    }
}
