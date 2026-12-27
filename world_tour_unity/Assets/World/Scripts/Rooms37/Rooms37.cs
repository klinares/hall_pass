using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World
{
    /// <summary>ROOMS37: the switches of the finished rooms (each false = before), the new wall and floor colours, and the pure rules the edit-mode tests check.
    /// All but the near walls' run-time mode act when a room is built again.</summary>
    public static class Rooms37
    {
        public static bool NearWalls = true;   // the missing near wall with door and windows, and the ceiling beams
        public static bool NoFrame = true;     // the posts, piers, ledges and tall cat tree that only framed the open side
        public static bool Plants = true;      // leafy plants in darker greens instead of the ball plants; low ones near the front
        public static bool Tables = true;      // wooden table tops
        public static bool Colours = true;     // clearer wall and floor colours
        public static bool Lettering = true;   // the game's own sign lettering inside the rooms
        public static bool Furniture = true;  // round-seated chairs with bowed backs; fluted shop counters with a brass foot rail
        public static bool Backdrop = true;    // the dog club's soft hills and clouds

        public static string C(string before, string after) { return Colours ? after : before; }
        public static string Leaf(string before, string after) { return Plants ? after : before; }

        // wall (or wainscot) against floor, per room: the pairs a test keeps apart
        public const string FloorMusic = "#b98a5c", WainMusic = "#24596a";
        public const string FloorPets = "#a9b7c4", WallPets = "#bfe8dc";
        public const string FloorFurniture = "#9c6b45", WallFurniture = "#e3edf0";
        public const string FloorCafe = "#8d5f3e", WallCafe = "#fff0d2";
        public const string FloorClub = "#a97c52", WallClub = "#d4ecf4";
        public static readonly string[][] Pairs = { new[] { FloorMusic, WainMusic }, new[] { FloorPets, WallPets }, new[] { FloorFurniture, WallFurniture }, new[] { FloorCafe, WallCafe }, new[] { FloorClub, WallClub } };

        /// <summary>Relative luminance (0..1) of "#rrggbb".</summary>
        public static float Luminance(string hex)
        {
            System.Func<int, float> lin = i =>
            {
                float v = System.Convert.ToInt32(hex.Substring(i, 2), 16) / 255f;
                return v <= 0.04045f ? v / 12.92f : (float)System.Math.Pow((v + 0.055f) / 1.055f, 2.4);
            };
            return 0.2126f * lin(1) + 0.7152f * lin(3) + 0.0722f * lin(5);
        }

        /// <summary>The solid rectangles (x, y) of a wall from xMin to xMax and 0 to <paramref name="height"/> with <paramref name="holes"/> cut out.</summary>
        public static List<Rect> WallPieces(float xMin, float xMax, float height, IList<Rect> holes)
        {
            var xs = new SortedSet<float> { xMin, xMax };
            var ys = new SortedSet<float> { 0f, height };
            foreach (var h in holes)
            {
                xs.Add(Mathf.Clamp(h.xMin, xMin, xMax)); xs.Add(Mathf.Clamp(h.xMax, xMin, xMax));
                ys.Add(Mathf.Clamp(h.yMin, 0f, height)); ys.Add(Mathf.Clamp(h.yMax, 0f, height));
            }
            var x = new List<float>(xs); var y = new List<float>(ys);
            var made = new List<Rect>();
            for (int j = 0; j + 1 < y.Count; j++)
            {
                float start = float.NaN;
                for (int i = 0; i < x.Count; i++)
                {
                    bool solid = i + 1 < x.Count;
                    if (solid)
                    {
                        var mid = new Vector2((x[i] + x[i + 1]) * 0.5f, (y[j] + y[j + 1]) * 0.5f);
                        foreach (var h in holes) if (h.Contains(mid)) { solid = false; break; }
                    }
                    if (solid) { if (float.IsNaN(start)) start = x[i]; }
                    else if (!float.IsNaN(start)) { made.Add(Rect.MinMaxRect(start, y[j], x[i], y[j + 1])); start = float.NaN; }
                }
            }
            return made;
        }
    }
}
