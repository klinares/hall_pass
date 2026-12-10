using UnityEngine;
using UnityEngine.SceneManagement;
using WorldTour.World.Graphics;

namespace WorldTour.World
{
    /// <summary>
    /// Stage 12X.1 (XMASCODE): gentle falling snow that follows the camera. Made by <see cref="SeasonRunner"/> inside the overlay scene only when the season is on,
    /// so it is gone with the overlay. One particle system (a soft white dot from the game's own GfxParticle shader, alpha blended, no new assets): a box a little
    /// wider than the view, above the camera, drifting down with a little wander. Half the density on the fast quality tier. Logs WT_SEASON_SNOW.
    /// </summary>
    public sealed class SeasonSnow : MonoBehaviour
    {
        public const float BoxWidth = 24f, Above = 5f, Fall = 1.4f, Life = 9.5f;
        public const float PrettyRate = 85f, FastRate = 40f;

        ParticleSystem _ps;
        Material _mat;
        Transform _cam;

        public static SeasonSnow Create(Scene scene)
        {
            var g = new GameObject("Snow12");
            SceneManager.MoveGameObjectToScene(g, scene);
            var s = g.AddComponent<SeasonSnow>();
            s.Build();
            return s;
        }

        /// <summary>Particles alive at most, and the emission rate, for a quality tier.</summary>
        public static void Budget(bool fast, out int maxParticles, out float rate)
        {
            rate = fast ? FastRate : PrettyRate;
            maxParticles = Mathf.CeilToInt(rate * Life) + 10;
        }

        void Build()
        {
            Material src = GfxAssets.Mat(GfxAssets.Dot);
            if (src == null) { Debug.Log("WT_SEASON_SNOW made=0 (no particle material)"); return; }
            _mat = new Material(src) { name = "season_snow (runtime)" };
            _mat.SetFloat("_Boost", 1f);
            _mat.SetFloat("_SrcBlend", 5f);   // SrcAlpha
            _mat.SetFloat("_DstBlend", 10f);  // OneMinusSrcAlpha: ordinary alpha, so the flakes show on a bright day too
            _ps = gameObject.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(Life * 0.85f, Life);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.97f, 0.98f, 1f, 0.9f), new Color(0.86f, 0.92f, 1f, 0.7f));
            main.startRotation = 0f;
            main.prewarm = true;
            var shape = _ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(BoxWidth, 0.5f, BoxWidth);
            var vel = _ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            vel.y = new ParticleSystem.MinMaxCurve(-Fall - 0.3f, -Fall + 0.3f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            var noise = _ps.noise;
            noise.enabled = true;
            noise.quality = ParticleSystemNoiseQuality.Low;
            noise.strength = 0.35f; noise.frequency = 0.3f; noise.scrollSpeed = 0.25f;
            var col = _ps.colorOverLifetime;
            col.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.06f), new GradientAlphaKey(1f, 0.9f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;
            var r = GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortMode = ParticleSystemSortMode.None;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            Follow();
            ApplyQuality();
            GfxQuality.Changed += ApplyQuality;
            _ps.Play();
        }

        void OnDestroy()
        {
            GfxQuality.Changed -= ApplyQuality;
            if (_mat != null) Destroy(_mat);
        }

        void ApplyQuality()
        {
            if (_ps == null) return;
            int max; float rate;
            Budget(GfxQuality.Fast, out max, out rate);
            if (GfxQuality.Lite) { rate *= 0.5f; max = Mathf.CeilToInt(rate * Life) + 10; }     // stage 18: Lite, half of Fast's snow (a quarter of Pretty's, like every particle)
            var main = _ps.main;
            main.maxParticles = max;
            var em = _ps.emission;
            em.rateOverTime = rate;
            Debug.Log("WT_SEASON_SNOW made=1 fast=" + (GfxQuality.Fast ? 1 : 0) + " rate=" + rate.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " max=" + max);
        }

        void LateUpdate() { Follow(); }

        void Follow()
        {
            if (_cam == null) { Camera c = Camera.main; if (c != null) _cam = c.transform; }
            if (_cam == null) return;
            Vector3 p = _cam.position + _cam.forward * 4f;
            transform.position = new Vector3(p.x, _cam.position.y + Above, p.z);
        }
    }
}
