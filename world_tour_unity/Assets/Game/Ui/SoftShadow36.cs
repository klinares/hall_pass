using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WorldTour.Game.Ui
{
    /// <summary>
    /// UI36: a card's soft shadow, made from the card's own mesh: two faint copies, lower and a little larger, drawn under it. No extra object, no texture,
    /// no blur pass; it is rebuilt only when the card's own mesh is. Nothing under Lite (<see cref="Ui36.NoShadow"/>).
    /// </summary>
    public sealed class SoftShadow36 : BaseMeshEffect
    {
        static readonly List<UIVertex> s_Card = new List<UIVertex>(), s_All = new List<UIVertex>();
        static readonly Color32 Tint = new Color32(0x3B, 0x2F, 0x4A, 255);

        /// <summary>Pure: a point moved away from the middle by <paramref name="by"/> on each axis (9-sliced corners move whole, so they stay round).</summary>
        public static Vector3 Spread(Vector3 p, Vector2 middle, float by)
        {
            if (p.x > middle.x + 0.01f) p.x += by; else if (p.x < middle.x - 0.01f) p.x -= by;
            if (p.y > middle.y + 0.01f) p.y += by; else if (p.y < middle.y - 0.01f) p.y -= by;
            return p;
        }

        static void Copy(Vector2 middle, float spread, float drop, float alpha)
        {
            for (int i = 0; i < s_Card.Count; i++)
            {
                UIVertex v = s_Card[i];
                Vector3 p = Spread(v.position, middle, spread); p.y -= drop;
                v.position = p;
                v.color = new Color32(Tint.r, Tint.g, Tint.b, (byte)(alpha * v.color.a));
                s_All.Add(v);
            }
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || Ui36.NoShadow || vh.currentVertCount == 0) return;
            s_Card.Clear(); s_All.Clear();
            vh.GetUIVertexStream(s_Card);
            Vector2 middle = ((RectTransform)transform).rect.center;
            Copy(middle, Ui36.ShadowSpread * 0.75f, Ui36.ShadowDrop + 1f, Ui36.ShadowAlpha * 0.4f);
            Copy(middle, Ui36.ShadowSpread * 0.25f, Ui36.ShadowDrop, Ui36.ShadowAlpha * 0.6f);
            s_All.AddRange(s_Card);
            vh.Clear();
            vh.AddUIVertexTriangleStream(s_All);
        }
    }
}
