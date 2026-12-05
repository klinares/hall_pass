using System;
using System.Collections.Generic;
using UnityEngine;
using WorldTour.World.Art12;
using WorldTour.World.Graphics;

namespace WorldTour.World
{
    /// <summary>
    /// Stage 12X.1 (XMASART): the tree's and the strings' lights. Each group is one shared emissive material; by day it glows a little, at night
    /// (<see cref="Xmas12Overlay.Night"/>) it glows fully and the three tree groups twinkle out of step. The fade twins of those materials follow.
    /// </summary>
    public sealed class Xmas12Twinkle : MonoBehaviour
    {
        [Serializable]
        public sealed class Light
        {
            public Material material;
            public Material twin;
            [ColorUsage(false, true)] public Color color = Color.white;
            public float speed = 1.3f, phase, depth = 0.45f;
            public bool steady;
            /// <summary>Drives the base colour (with its alpha) instead of the emission: the additive glow shells.</summary>
            public bool baseColor;
        }

        public Light[] lights = new Light[0];
        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), BaseColor = Shader.PropertyToID("_BaseColor");
        float _glow = 0.12f;

        void Update()
        {
            float night = Xmas12Overlay.Night;
            _glow = Mathf.Lerp(_glow, Mathf.Lerp(0.14f, 1f, night), Time.unscaledDeltaTime * 3f);
            float t = Time.time;
            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (l == null || l.material == null) continue;
                float k = l.steady ? 1f - l.depth * 0.15f * (0.5f + 0.5f * Mathf.Sin(t * 0.7f + l.phase)) : 1f - l.depth * (0.5f + 0.5f * Mathf.Sin(t * l.speed + l.phase));
                if (l.baseColor) { float g = night * k; l.material.SetColor(BaseColor, new Color(l.color.r, l.color.g, l.color.b, l.color.a * g)); continue; }
                Color c = l.color * (_glow * k);
                l.material.SetColor(Emission, c);
                if (l.twin != null) l.twin.SetColor(Emission, c);
            }
        }

        void OnDestroy()
        {
            for (int i = 0; i < lights.Length; i++)
                if (lights[i] != null && lights[i].material != null && !lights[i].baseColor) lights[i].material.SetColor(Emission, lights[i].color * 0.14f);   // the asset is left as it was made
        }
    }
}
