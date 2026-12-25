using System;

namespace WorldTour.World.Bake22
{
    /// <summary>BAKE22: the room's side of bench/LOOK_FORMAT.md (<c>1|BAKE|SLASHES|TOPPINGS</c>): joins the looks the steps of one bake hand back into the one look that is saved.</summary>
    public static class BakeLook
    {
        public const int Max = 400, SlashChars = 2, ToppingChars = 3, MaxSlashes = 5, MaxToppings = 60;

        public static bool Is(string look) { return look != null && look.StartsWith("1|", StringComparison.Ordinal) && look.Length <= Max && look.Split('|').Length == 4; }
        public static string Clip(string look) { return Is(look) ? look : ""; }

        /// <summary>The newer look over the older one: a given bake or slashes replace; toppings that carry on from the older ones replace them, others are added after.</summary>
        public static string Merge(string older, string newer)
        {
            if (!Is(newer)) return Clip(older);
            if (!Is(older)) return newer;
            string[] a = older.Split('|'), b = newer.Split('|');
            string bake = b[1].Length > 0 ? b[1] : a[1], slash = b[2].Length > 0 ? b[2] : a[2];
            string top = b[3].StartsWith(a[3], StringComparison.Ordinal) ? b[3] : a[3] + b[3];
            if (top.Length > MaxToppings * ToppingChars) top = top.Substring(0, MaxToppings * ToppingChars);
            return "1|" + bake + "|" + slash + "|" + top;
        }

        /// <summary>A bake that ended golden: a look with no bake in it gets 100, so the case and the window show it golden.</summary>
        public static string Golden(string look)
        {
            if (!Is(look)) return "1|100||";
            string[] a = look.Split('|');
            return a[1].Length > 0 ? look : "1|100|" + a[2] + "|" + a[3];
        }
    }
}
