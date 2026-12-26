using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Graphics
{
    /// <summary>
    /// Phase 11A: soft contact shadows under characters: flat quads drawing gfx_blob (WorldTour/SoftDisc, a dark lilac disc with a soft
    /// edge). They are NOT children of the characters (the avatar and wardrobe code rebuild what hangs under the Star and Riff); one
    /// "GfxBlobs" object per scene keeps them under their targets in LateUpdate: a position copy per character (at most about 15), plus
    /// the stage height (HeightZone) so the disc rises onto the stage with her.
    /// </summary>
    public sealed class BlobShadow : MonoBehaviour
    {
        public const string ObjectName = "GfxBlobs";
        const float Lift = 0.035f;
        readonly List<Transform> _targets = new List<Transform>();
        readonly List<Transform> _blobs = new List<Transform>();
        readonly List<Material> _mats = new List<Material>();

        void OnDestroy() { foreach (var m in _mats) if (m != null) Destroy(m); _mats.Clear(); }

        public int Count { get { return _blobs.Count; } }

        /// <summary>Adds a shadow under <paramref name="target"/> (its root, at the feet) unless it has one. <paramref name="diameter"/> in metres.</summary>
        public static bool Attach(Transform target, float diameter)
        {
            if (target == null) return false;
            Material m = GfxAssets.Disc(false);
            if (m == null) return false;
            BlobShadow host = null;
            foreach (GameObject r in target.gameObject.scene.GetRootGameObjects())
                if (r.name == ObjectName) { host = r.GetComponent<BlobShadow>(); break; }
            if (host == null)
            {
                var g = new GameObject(ObjectName);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, target.gameObject.scene);
                host = g.AddComponent<BlobShadow>();
            }
            if (host._targets.Contains(target)) return false;
            // its own copy of the material and no parent (the way the test discs that did show in the web build were made)
            var own = new Material(m) { name = "gfx_blob " + target.name };
            host._mats.Add(own);
            GameObject b = GfxAssets.Drawn("GfxBlob_" + target.name, null, GfxAssets.FlatQuad, own);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(b, target.gameObject.scene);
            b.transform.localScale = new Vector3(diameter, 1f, diameter * 0.9f);
            host._targets.Add(target);
            host._blobs.Add(b.transform);
            host.Follow(host._targets.Count - 1);
            return true;
        }

        void LateUpdate() { for (int i = 0; i < _blobs.Count; i++) Follow(i); }

        void Follow(int i)
        {
            Transform t = _targets[i], b = _blobs[i];
            if (b == null) return;
            bool on = t != null && t.gameObject.activeInHierarchy;
            if (b.gameObject.activeSelf != on) b.gameObject.SetActive(on);
            if (!on) return;
            Vector3 p = t.position;
            p.y += HeightZone.Sample(p) + Lift;
            if ((b.position - p).sqrMagnitude > 1e-6f) b.position = p;      // flat and round enough: no need to turn with her
        }

        /// <summary>Test log: where each disc is and whether a camera drew it last frame.</summary>
        public string Describe()
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < _blobs.Count; i++)
            {
                if (_blobs[i] == null) continue;
                var r = _blobs[i].GetComponent<Renderer>();
                sb.Append(_blobs[i].name).Append('@').Append(_blobs[i].position.ToString("F2")).Append(r != null && r.isVisible ? " seen" : " unseen")
                  .Append(r != null && r.enabled ? "" : " disabled").Append(" scale=").Append(_blobs[i].lossyScale.ToString("F2")).Append("; ");
                if (i == 0 && r != null && r.sharedMaterial != null)
                {
                    Material m = r.sharedMaterial;
                    sb.Append("[mat ").Append(m.name).Append(" color=").Append(m.GetColor("_Color")).Append(" src=").Append(m.GetFloat("_SrcBlend")).Append(" dst=").Append(m.GetFloat("_DstBlend"))
                      .Append(" lift=").Append(m.GetFloat("_Lift")).Append(" queue=").Append(m.renderQueue).Append("] ");
                }
            }
            return sb.ToString();
        }
    }

    /// <summary>
    /// Phase 11A: the hub's lamps and windows at night. Each lamp has a glow (a small bright bulb that blooms, and a warm pool of light on
    /// the ground, gfx_lamp_pool additive); each lit window swaps its material to gfx_window_lit (or the warmer gfx_window_lit2) at night
    /// and back by day. Switching is staggered over a second or two so the street lights up one by one. No real lights are added
    /// (additional lights are off in the pipeline); the bloom makes the glow.
    /// </summary>
    public sealed class NightLights : MonoBehaviour
    {
        readonly List<GameObject> _glows = new List<GameObject>();
        readonly List<Renderer> _windows = new List<Renderer>();
        readonly List<Material> _day = new List<Material>();
        readonly List<Material> _night = new List<Material>();
        bool? _on;
        Coroutine _run;

        public int LampCount { get { return _glows.Count; } }
        public int WindowCount { get { return _windows.Count; } }

        /// <summary>Adds a lamp: the bulb at <paramref name="head"/> (world), the light pool on the ground under it.</summary>
        public void AddLamp(Transform lamp, Vector3 head, float poolDiameter)
        {
            Material bulb = GfxAssets.Tinted(GfxAssets.Bulb, "_Color", new Color(4.5f, 3f, 1.3f)), pool = GfxAssets.Disc(true);
            if (bulb == null || pool == null) return;
            var glow = new GameObject("GfxLampGlow");
            glow.transform.SetParent(transform, false);
            GameObject b = GfxAssets.Drawn("Bulb", glow.transform, GfxAssets.Sphere, bulb);
            b.transform.position = head;
            b.transform.localScale = Vector3.one * 0.36f;
            GameObject p = GfxAssets.Drawn("Pool", glow.transform, GfxAssets.FlatQuad, pool);
            p.transform.position = new Vector3(head.x, lamp.position.y + 0.03f, head.z);
            p.transform.localScale = new Vector3(poolDiameter, 1f, poolDiameter);
            glow.SetActive(_on == true);
            _glows.Add(glow);
        }

        /// <summary>Adds a window that lights at night (<paramref name="warm"/> picks the warmer of the two lit materials).</summary>
        public void AddWindow(Renderer r, bool warm)
        {
            Material lit = warm ? GfxAssets.Tinted(GfxAssets.WindowLit2, "_Color", new Color(1.8f, 1.1f, 0.45f)) : GfxAssets.Tinted(GfxAssets.WindowLit, "_Color", new Color(1.7f, 1.25f, 0.6f));
            if (r == null || lit == null) return;
            _windows.Add(r); _day.Add(r.sharedMaterial); _night.Add(lit);
            if (_on == true) r.sharedMaterial = lit;
        }

        /// <summary>Lamps and windows on (night) or off. The first call switches at once; later ones are staggered.</summary>
        public void SetNight(bool on)
        {
            if (_on == on) return;
            bool first = _on == null;
            _on = on;
            if (_run != null) StopCoroutine(_run);
            if (first || !isActiveAndEnabled) { for (int i = 0; i < _glows.Count + _windows.Count; i++) Switch(i, on); return; }
            _run = StartCoroutine(Stagger(on));
        }

        /// <summary>
        /// Draws every lamp glow and lit window for two frames at arrival, then puts the right state back: the web build links a shader program the
        /// first time it is drawn (tens of ms), and that should happen while the place loads, not at dusk.
        /// </summary>
        public IEnumerator Prewarm()
        {
            int n = _glows.Count + _windows.Count;
            if (n == 0 || _on == true) yield break;
            for (int i = 0; i < n; i++) Switch(i, true);
            yield return null; yield return null;
            for (int i = 0; i < n; i++) Switch(i, _on == true);
        }

        void Switch(int i, bool on)
        {
            if (i < _glows.Count) { if (_glows[i] != null) _glows[i].SetActive(on); return; }
            i -= _glows.Count;
            if (_windows[i] != null) _windows[i].sharedMaterial = on ? _night[i] : _day[i];
        }

        IEnumerator Stagger(bool on)
        {
            int n = _glows.Count + _windows.Count;
            var order = new List<int>(n);
            for (int i = 0; i < n; i++) order.Add(i);
            var rng = new System.Random(n * 31 + (on ? 1 : 0));
            for (int i = n - 1; i > 0; i--) { int j = rng.Next(i + 1); int t = order[i]; order[i] = order[j]; order[j] = t; }
            float per = n > 0 ? 1.6f / n : 0f;
            foreach (int i in order) { Switch(i, on); if (per > 0f) yield return new WaitForSeconds(per); }
            _run = null;
        }
    }

    /// <summary>
    /// Phase 11A: ambient particles over an area: falling leaves (or blossom petals) under the trees, fireflies over the park at night.
    /// One ParticleSystem built in code (Unity simulates it off the main thread), no textures (gfx_particle_leaf / gfx_particle_dot draw
    /// the shapes). Counts follow <see cref="GfxQuality.ParticleScale"/>; reduced motion keeps them (they are slow and small).
    /// </summary>
    public sealed class AmbientParticles : MonoBehaviour
    {
        public enum Kind { Leaves, Petals, Fireflies }

        public Kind kind;
        public Bounds area;
        ParticleSystem _ps;
        bool _on = true;

        public static AmbientParticles Create(Transform parent, Kind kind, Bounds area, bool startOn)
        {
            var g = new GameObject("GfxParticles_" + kind);
            g.transform.SetParent(parent, false);
            g.SetActive(false);
            var a = g.AddComponent<AmbientParticles>();
            a.kind = kind; a.area = area; a._on = startOn;
            a.Build();
            g.SetActive(true);
            return a;
        }

        void Build()
        {
            bool flies = kind == Kind.Fireflies;
            Material mat = GfxAssets.Mat(flies ? GfxAssets.Dot : GfxAssets.Leaf);
            if (mat == null) return;
            if (flies) { mat = new Material(mat) { name = "gfx_fireflies (runtime)" }; mat.SetFloat("_Boost", 4.5f); _own = mat; }   // bright enough to bloom
            transform.position = area.center;
            _ps = gameObject.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main;
            main.loop = true;
            main.playOnAwake = _on;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.prewarm = true;
            var shape = _ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = area.size;
            var noise = _ps.noise;
            noise.enabled = true;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var col = _ps.colorOverLifetime;
            col.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;
            var r = GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortMode = ParticleSystemSortMode.None;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            if (flies)
            {
                main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.26f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.35f), new Color(0.8f, 1f, 0.4f));
                noise.strength = 0.45f; noise.frequency = 0.35f; noise.scrollSpeed = 0.2f;
            }
            else
            {
                bool petals = kind == Kind.Petals;
                main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.13f, 0.22f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = petals
                    ? new ParticleSystem.MinMaxGradient(new Color(1f, 0.78f, 0.87f), new Color(0.98f, 0.6f, 0.75f))
                    : new ParticleSystem.MinMaxGradient(new Color(0.98f, 0.72f, 0.3f), new Color(0.6f, 0.8f, 0.32f));
                var vel = _ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
                vel.y = new ParticleSystem.MinMaxCurve(-0.55f, -0.35f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
                var rot = _ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-1.6f, 1.6f);
                noise.strength = 0.3f; noise.frequency = 0.4f; noise.scrollSpeed = 0.3f;
            }
            ApplyQuality();
            GfxQuality.Changed += ApplyQuality;      // playOnAwake starts it when the object turns on (night-only ones wait for SetOn)
        }

        Material _own;

        void OnDestroy() { GfxQuality.Changed -= ApplyQuality; if (_own != null) Destroy(_own); }

        void ApplyQuality()
        {
            if (_ps == null) return;
            float scale = GfxQuality.ParticleScale;
            float areaXZ = Mathf.Max(1f, area.size.x * area.size.z);
            float rate = kind == Kind.Fireflies ? Mathf.Clamp(areaXZ / 25f, 6f, 16f) : Mathf.Clamp(areaXZ / 60f, 2f, 7f);
            var main = _ps.main;
            main.maxParticles = Mathf.RoundToInt((kind == Kind.Fireflies ? 130 : 80) * scale);
            var em = _ps.emission;
            em.rateOverTime = rate * scale;
        }

        /// <summary>Night-only particles: one particle for two frames at arrival, so their shader is linked during the load (see NightLights.Prewarm).</summary>
        public IEnumerator Prewarm()
        {
            if (_ps == null || _on) yield break;
            _ps.Emit(1);
            yield return null; yield return null;
            if (!_on) _ps.Clear(true);
        }

        /// <summary>For night-only particles: start or stop (the ones in the air finish their life).</summary>
        public void SetOn(bool on)
        {
            if (_on == on) return;
            _on = on;
            if (_ps == null) return;
            if (on) _ps.Play(); else _ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    /// <summary>
    /// Phase 11A: confetti. <see cref="Burst"/> throws a cloud of paper chips up from a point; they flutter down for about four seconds.
    /// One ParticleSystem per scene, made on first use. The show success moment calls it (GfxRunner, when the ticket closes after a show).
    /// </summary>
    public static class Confetti
    {
        public const string Log = "WT_GFX_CONFETTI";
        /// <summary>POL34: chips of 10 to 16 cm (they were 18 to 28 cm, sheets of paper beside her). Off: false.</summary>
        public static bool SmallChips = true;
        static ParticleSystem s_Ps;

        static readonly Color[] Colors =
        {
            new Color(1f, 0.55f, 0.75f), new Color(1f, 0.85f, 0.3f), new Color(0.55f, 0.8f, 1f), new Color(0.7f, 0.95f, 0.55f),
            new Color(0.78f, 0.62f, 1f), new Color(1f, 1f, 1f), new Color(1f, 0.6f, 0.4f),
        };

        /// <summary>A burst of <paramref name="count"/> chips (scaled down in Fast) rising from <paramref name="at"/>.</summary>
        public static void Burst(Vector3 at, int count = 160)
        {
            ParticleSystem ps = Get();
            if (ps == null) return;
            int n = Mathf.Max(10, Mathf.RoundToInt(count * GfxQuality.ParticleScale));
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            ps.transform.position = at;
            if (!ps.isPlaying) ps.Play();
            var rng = new System.Random(Time.frameCount);
            for (int i = 0; i < n; i++)
            {
                ep.startColor = Colors[rng.Next(Colors.Length)];
                ps.Emit(ep, 1);
            }
            Debug.Log(Log + " n=" + n + " at=" + at.ToString("F1"));
        }

        static ParticleSystem Get()
        {
            if (s_Ps != null) return s_Ps;
            Material mat = GfxAssets.Mat(GfxAssets.Chip);
            if (mat == null) return null;
            var g = new GameObject("GfxConfetti");
            g.SetActive(false);
            s_Ps = g.AddComponent<ParticleSystem>();
            s_Ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = s_Ps.main;
            main.loop = false; main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 5.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(7f, 10f);
            main.startSize = SmallChips ? new ParticleSystem.MinMaxCurve(0.11f, 0.17f) : new ParticleSystem.MinMaxCurve(0.18f, 0.28f);   // POL34
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0.35f;
            main.maxParticles = 400;
            var em = s_Ps.emission; em.enabled = false;
            var shape = s_Ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 28f; shape.radius = 0.8f;
            shape.rotation = new Vector3(-90f, 0f, 0f);    // the cone opens upwards
            var limit = s_Ps.limitVelocityOverLifetime;
            limit.enabled = true; limit.limit = 1.8f; limit.dampen = 0.08f;
            var rot = s_Ps.rotationOverLifetime;
            rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
            var noise = s_Ps.noise;
            noise.enabled = true; noise.quality = ParticleSystemNoiseQuality.Low; noise.strength = 0.6f; noise.frequency = 0.6f;
            var col = s_Ps.colorOverLifetime;
            col.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortMode = ParticleSystemSortMode.None;
            g.SetActive(true);
            return s_Ps;
        }
    }
}
