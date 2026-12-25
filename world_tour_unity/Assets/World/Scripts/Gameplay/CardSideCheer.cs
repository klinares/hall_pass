using System.Collections;
using UnityEngine;
using WorldTour.Game.Show;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// POL33: the confetti at the hand-over. The usual burst rises from the card's top edge, where the pastry is held. This one leaves the card's two sides and
    /// falls beside it: no bit is ever higher than the card's top edge or over the card. Off: <see cref="On"/> = false (the usual burst).
    /// </summary>
    public static class CardSideCheer
    {
        public static bool On = true;
        public const float Life = 0.85f, Gravity = 700f, Under = 16f;

        /// <summary>Where bit <paramref name="i"/> starts and how it flies; a, b, c, d are 0..1. Even bits go left, odd go right.</summary>
        public static void Plan(int i, float left, float right, float top, float height, float size, float a, float b, float c, out Vector2 at, out Vector2 vel)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float ceiling = top - Under - size;
            float y = ceiling - 20f - a * Mathf.Max(0f, height * 0.5f);
            at = new Vector2((side < 0f ? left : right) + side * (size + 8f), y);
            float up = Mathf.Min(60f + 200f * b, Mathf.Sqrt(2f * Gravity * Mathf.Max(0f, ceiling - y)));
            vel = new Vector2(side * (70f + 190f * c), up);
        }

        public static IEnumerator Run(RectTransform dialog, RectTransform canvas, RectTransform fade)
        {
            yield return null;   // the card is up by now
            if (dialog == null || canvas == null || !dialog.gameObject.activeSelf) yield break;
            int n = LiteLevel.On ? 20 : 36;
            RectTransform layer = ShowUi.Rect("Cheer", canvas);
            ShowUi.Stretch(layer);
            CanvasGroup group = layer.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
            var corners = new Vector3[4];
            dialog.GetWorldCorners(corners);
            Vector3 lo = layer.InverseTransformPoint(corners[0]), hi = layer.InverseTransformPoint(corners[2]);
            layer.SetAsLastSibling();
            if (fade != null) fade.SetAsLastSibling();
            Color[] colours = { new Color(1f, 0.74f, 0.10f), new Color(0.95f, 0.30f, 0.28f), new Color(0.20f, 0.45f, 0.95f), new Color(0.20f, 0.72f, 0.35f), new Color(0.93f, 0.35f, 0.68f) };
            var bits = new RectTransform[n]; var vel = new Vector2[n]; var spin = new float[n];
            var rng = new System.Random(33);
            for (int i = 0; i < n; i++)
            {
                RectTransform r = ShowUi.Rect("Bit", layer);
                float w = 15f + (float)rng.NextDouble() * 9f;
                Vector2 at;
                Plan(i, lo.x, hi.x, hi.y, hi.y - lo.y, w, (float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble(), out at, out vel[i]);
                ShowUi.Place(r, new Vector2(.5f, .5f), new Vector2(w, w * 0.6f), at);
                var img = r.gameObject.AddComponent<UnityEngine.UI.Image>(); img.color = colours[i % colours.Length]; img.raycastTarget = false;
                r.localRotation = Quaternion.Euler(0, 0, (float)rng.NextDouble() * 360f);
                bits[i] = r; spin[i] = (float)(rng.NextDouble() - 0.5) * 700f;
            }
            float t = 0f;
            while (t < Life && layer != null)
            {
                float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01((Life - t) / 0.25f);
                for (int i = 0; i < n; i++)
                {
                    vel[i].y -= Gravity * dt;
                    bits[i].anchoredPosition += vel[i] * dt;
                    bits[i].Rotate(0, 0, spin[i] * dt);
                }
                yield return null;
            }
            if (layer != null) Object.Destroy(layer.gameObject);
        }
    }
}
