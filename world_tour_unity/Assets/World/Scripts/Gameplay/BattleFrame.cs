using System.Collections;
using UnityEngine;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// GREMFIX (stage 13): how a gremlin battle frames the picture. Everyday gremlins only (bosses keep their own framing): the play camera moves in
    /// (<see cref="CamZoom"/>, eased by the follow camera), the gremlin is scaled so it stands about half her height on screen
    /// (<see cref="Fraction"/>), and it hops to a spot on its own side of her (<see cref="SideSpot"/>), right of her and Bellatrix, beside the open part of the screen.
    /// Plain statics, so the numbers test in edit mode. The same helper serves the Christmas hunt battles.
    /// </summary>
    public static class BattleFrame
    {
        /// <summary>How much of the usual lens distance is kept while a battle runs (smaller = closer).</summary>
        public const float CamZoom = 0.66f;
        /// <summary>Her height in metres when it cannot be measured.</summary>
        public const float DefaultHeight = 1.7f;
        /// <summary>The gremlin's scale limits (a fit never shrinks it below 0.6 or grows it past 3 times what it was).</summary>
        public const float MinScale = 0.6f, MaxScale = 3f;
        /// <summary>The metres from her the gremlin hops to, to the right on screen (first free one is used).</summary>
        public static readonly float[] Sides = { 0.75f, 0.65f, 0.9f, 0.55f };

        /// <summary>The gremlin's height as a fraction of hers: 0.5 for every size (round 2: the large one is capped at half too, so it stays clear of the panel).</summary>
        public static float Fraction(int sizeIndex) { return 0.5f; }

        /// <summary>The scale to multiply a gremlin of <paramref name="height"/> metres by so it is <paramref name="fraction"/> of <paramref name="herHeight"/> tall.</summary>
        public static float Fit(float height, float herHeight, float fraction)
        {
            if (height < 0.05f) return 1f;
            if (herHeight < 1.2f || herHeight > 2.4f) herHeight = DefaultHeight;
            return Mathf.Clamp(herHeight * fraction / height, MinScale, MaxScale);
        }

        /// <summary>The height of everything drawn under a transform (particles and trails left out).</summary>
        public static float HeightOf(Transform t)
        {
            if (t == null) return 0f;
            bool any = false; Bounds b = new Bounds();
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(false))
            {
                if (r == null || !r.enabled || r is ParticleSystemRenderer || r is TrailRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return any ? b.size.y : 0f;
        }

        /// <summary>The ground spot beside her on the right of the screen (the camera's right, flattened), a little behind her; null when none of the sides is free.</summary>
        public static Vector3? SideSpot(Vector3 her, Vector3 camRight, System.Func<Vector3, bool> blocked)
        {
            camRight.y = 0f;
            camRight = camRight.sqrMagnitude > 0.01f ? camRight.normalized : Vector3.right;
            foreach (float s in Sides)
            {
                Vector3 p = her + camRight * s + Vector3.forward * 0.15f;
                if (blocked == null || !blocked(p)) return p;
            }
            return null;
        }

        /// <summary>The gremlin hops (a short arc on the ground, in real time) from where it is to <paramref name="to"/>, turning to face <paramref name="face"/>.</summary>
        public static IEnumerator Hop(Transform g, Vector3 to, Transform face, float seconds)
        {
            if (g == null) yield break;
            Vector3 from = g.position;
            to.y = from.y;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                if (g == null) yield break;
                float k = Mathf.Clamp01(t / seconds);
                Vector3 p = Vector3.Lerp(from, to, k * k * (3f - 2f * k));
                p.y = from.y + Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2f)) * 0.2f;   // two small hops
                g.position = p;
                Turn(g, face);
                yield return null;
            }
            if (g != null) { g.position = to; Turn(g, face); }
        }

        /// <summary>Turns a gremlin round to face a target (flat).</summary>
        public static void Turn(Transform g, Transform face)
        {
            if (g == null || face == null) return;
            Vector3 d = face.position - g.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) g.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }
    }
}
