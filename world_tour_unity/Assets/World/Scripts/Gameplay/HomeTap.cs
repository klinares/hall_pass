using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// BUILD35: which standing piece a finger means while she decorates. A small piece (one cell) was only as big on the glass as its own box, about 26 points.
    /// On touch a small piece now answers to at least 44 points. A tap on a piece's own box always wins over a neighbour's added margin; where two margins overlap
    /// the nearer piece wins. Rugs stay underneath everything, as before. The mouse passes a minimum of 0 and behaves as before.
    /// </summary>
    public static class HomeTap
    {
        /// <summary>False = a finger hits only a piece's own box, as before.</summary>
        public static bool On = true;
        public const float MinPoints = 44f;

        /// <summary>One piece as the tap sees it: whether the ray went through its own box (and how far along), and its place on the screen.</summary>
        public struct Piece
        {
            public int Index;
            public bool Own, Rug;
            public float Distance;
            public Rect Screen;
        }

        /// <summary>The smallest target in screen pixels for a finger (0 = no margin: the mouse, or the switch off).</summary>
        public static float MinPixels(bool finger, float cssPerPixel) { return finger && On ? MinPoints / Mathf.Max(0.01f, cssPerPixel) : 0f; }

        /// <summary>The index of the piece meant, or -1: a standing piece's own box, then a small piece's margin, then a rug.</summary>
        public static int Pick(List<Piece> pieces, Vector2 tap, float minPixels)
        {
            int own = -1, near = -1, rug = -1;
            float ownD = float.MaxValue, nearD = float.MaxValue, rugD = float.MaxValue;
            for (int i = 0; i < pieces.Count; i++)
            {
                Piece p = pieces[i];
                if (p.Own)
                {
                    if (p.Rug) { if (p.Distance < rugD) { rugD = p.Distance; rug = p.Index; } }
                    else if (p.Distance < ownD) { ownD = p.Distance; own = p.Index; }
                }
                else if (!p.Rug && InMargin(p.Screen, tap, minPixels))
                {
                    float d = (p.Screen.center - tap).sqrMagnitude;
                    if (d < nearD) { nearD = d; near = p.Index; }
                }
            }
            return own >= 0 ? own : near >= 0 ? near : rug;
        }

        /// <summary>Is the tap inside the piece's place grown to the minimum? Only a piece smaller than the minimum on some side is grown at all.</summary>
        public static bool InMargin(Rect place, Vector2 tap, float minPixels)
        {
            if (place.width <= 0f || place.height <= 0f || (place.width >= minPixels && place.height >= minPixels)) return false;
            Vector2 c = place.center;
            return Mathf.Abs(tap.x - c.x) <= Mathf.Max(place.width, minPixels) * 0.5f && Mathf.Abs(tap.y - c.y) <= Mathf.Max(place.height, minPixels) * 0.5f;
        }

        /// <summary>The screen rectangle round a box in the room; empty if any corner is behind the camera.</summary>
        public static Rect ScreenRect(Camera cam, Bounds box)
        {
            Vector2 lo = new Vector2(float.MaxValue, float.MaxValue), hi = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 8; i++)
            {
                Vector3 e = box.extents;
                Vector3 s = cam.WorldToScreenPoint(box.center + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z));
                if (s.z <= 0f) return new Rect();
                lo = Vector2.Min(lo, s); hi = Vector2.Max(hi, s);
            }
            return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
        }
    }
}
