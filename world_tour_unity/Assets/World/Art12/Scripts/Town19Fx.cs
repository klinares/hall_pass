using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using WorldTour.World.Graphics;
using WorldTour.World;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// GFX19 (town): the Standard tier's extra looks on the hub (Hub12), all made in code at the scene's load and all visual only: coloured depth haze, light shafts between the buildings,
    /// chimney smoke, layered clouds, a flock of birds, a layered skyline beyond the walkable edges, and a gentle bloom/vignette volume. The Lite level builds none of them (LiteLevel.On).
    /// THE SWITCH: <see cref="Gfx19Default"/> "off" (nothing is built; the build is the live one) or "on". With "off", a build still obeys the test URL ?wt_test&amp;gfx19=on, and
    /// ?gfx19off=haze,shafts,smoke,clouds,birds,skyline,post switches single groups off so every group's cost can be read from one build. Logs WT_GFX19.
    /// </summary>
    public sealed class Town19Fx : MonoBehaviour
    {
        /// <summary>"off" until the lead's go-live; "on" builds the effects on the hub for the Standard tier.</summary>
        public const string Gfx19Default = "off";

        static string Url { get { return Application.absoluteURL ?? ""; } }
        static bool Enabled()
        {
            if (Gfx19Default == "on") return true;
            string u = Url;
            return u.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0 && u.IndexOf("gfx19=on", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded; }

        static void OnLoaded(Scene s, LoadSceneMode mode)
        {
            if (s.name != "Hub12" || !Enabled()) return;
            var g = new GameObject("Town19Fx");
            SceneManager.MoveGameObjectToScene(g, s);
            g.AddComponent<Town19Fx>();
        }

        string _off = "";
        bool Has(string group) { return _off.IndexOf(group, StringComparison.Ordinal) < 0; }

        Transform _fx;               // everything built hangs here; hidden in Lite
        Camera _cam;
        Material _add, _alpha, _flat;
        readonly List<Transform> _facers = new List<Transform>();      // cards that turn their face to the camera (about the vertical axis)
        readonly List<Transform> _clouds = new List<Transform>();
        readonly List<Vector3> _cloudHome = new List<Vector3>();
        readonly List<Bird> _birds = new List<Bird>();
        class Bird { public Transform body, wl, wr; public float r, h, sp, ph; public Vector2 c; }
        Color _fogMine, _fogSeen; bool _fogOn; static readonly Color Cool = new Color(0.80f, 0.90f, 1.0f, 1f);
        Volume _vol; bool _lite;
        string _info = "";

        void Start()
        {
            string u = Url; int i = u.IndexOf("gfx19off=", StringComparison.Ordinal);
            if (i >= 0) { _off = u.Substring(i + 9); int e = _off.IndexOfAny(new[] { '&', '#' }); if (e >= 0) _off = _off.Substring(0, e); }
            _cam = Camera.main;
            var root = new GameObject("Fx"); root.transform.SetParent(transform, false); _fx = root.transform;
            Material dot = GfxAssets.Mat(GfxAssets.Dot);
            if (dot != null)
            {
                _add = new Material(dot) { name = "g19_add" }; _add.SetFloat("_SrcBlend", 1f); _add.SetFloat("_DstBlend", 1f);
                _alpha = new Material(dot) { name = "g19_alpha" }; _alpha.SetFloat("_SrcBlend", 5f); _alpha.SetFloat("_DstBlend", 10f);
            }
            Material bulb = GfxAssets.Mat(GfxAssets.Bulb);
            if (bulb != null) _flat = bulb;
            // GFX19C: the sky groups (shafts, clouds, smoke, birds, skyline) cannot be seen from the default camera, so they are built only with ?gfx19legacy
            if (Url.IndexOf("gfx19legacy", StringComparison.Ordinal) >= 0)
            {
                if (Has("shafts")) BuildShafts();
                if (Has("clouds")) BuildClouds();
                if (Has("smoke")) BuildSmoke();
                if (Has("birds")) BuildBirds();
                if (Has("skyline")) BuildSkyline();
            }
            if (Has("post")) BuildPost();
            if (Has("sheen")) BuildSheen();
            if (Has("probe")) BuildProbe();
            if (Has("contact")) BuildContact();
            _fogOn = Has("haze");
            if (_fogOn) PrepHaze();
            Debug.Log("WT_GFX19 on off=[" + _off + "] " + _info);
            ApplyLite();
        }

        void ApplyLite()
        {
            _lite = LiteLevel.On;
            if (_fx != null) _fx.gameObject.SetActive(!_lite);
            if (_vol != null) _vol.enabled = !_lite;
            for (int i = 0; i < _wet.Count; i++) if (_wet[i].r != null) _wet[i].r.sharedMaterial = _lite ? _wet[i].dry : _wet[i].wet;
            if (_probe != null) _probe.gameObject.SetActive(!_lite);
            if (_contact != null) _contact.gameObject.SetActive(!_lite);
            if (RenderSettings.fog && _hazeOn) { if (_lite) UndoHaze(); else DoHaze(); }
        }

        // ---------- GFX19C: in-frame looks ----------
        struct Wet { public Renderer r; public Material dry, wet; }
        readonly List<Wet> _wet = new List<Wet>();
        ReflectionProbe _probe; Transform _contact;
        bool _hazeOn; float _fogD0, _fogE0; FogMode _fogM0;

        void BuildSheen()
        {
            // the cobbles: a runtime copy of each cobble material with a wet look (more smoothness, specular on, a stronger normal map, a shade darker)
            var cache = new Dictionary<Material, Material>(); int n = 0;
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != gameObject.scene) continue;
                Material m = r.sharedMaterial; if (m == null || !m.name.StartsWith("t12_cobble", StringComparison.Ordinal)) continue;
                Material w; if (!cache.TryGetValue(m, out w))
                {
                    w = new Material(m) { name = m.name + "_wet19" };
                    w.EnableKeyword("_NORMALMAP"); w.DisableKeyword("_SPECULARHIGHLIGHTS_OFF"); w.EnableKeyword("_ENVIRONMENTREFLECTIONS_ON"); w.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                    if (w.HasProperty("_SpecularHighlights")) w.SetFloat("_SpecularHighlights", 1f);
                    if (w.HasProperty("_EnvironmentReflections")) w.SetFloat("_EnvironmentReflections", 1f);
                    if (w.HasProperty("_Smoothness")) w.SetFloat("_Smoothness", 0.62f);
                    if (w.HasProperty("_BumpScale")) w.SetFloat("_BumpScale", 1.5f);
                    if (w.HasProperty("_BaseColor")) w.SetColor("_BaseColor", w.GetColor("_BaseColor") * 0.86f);
                    cache[m] = w;
                }
                _wet.Add(new Wet { r = r, dry = m, wet = w }); n++;
            }
            _info += "sheen=" + n + " ";
        }

        void BuildProbe()
        {
            // one small reflection probe over the main street, rendered once at 64 px, so the wet cobbles and glass show the buildings and sky
            var g = new GameObject("Probe19"); g.transform.SetParent(transform, false); g.transform.position = new Vector3(-4f, 3f, -4f);
            _probe = g.AddComponent<ReflectionProbe>();
            _probe.mode = ReflectionProbeMode.Realtime; _probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting; _probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            _probe.resolution = 64; _probe.size = new Vector3(116f, 20f, 62f); _probe.boxProjection = true; _probe.intensity = 0.9f; _probe.hdr = false; _probe.cullingMask = ~0;
            _probe.RenderProbe();
            _info += "probe=1 ";
        }

        void BuildContact()
        {
            // a soft dark disc under every townsperson (Townsperson only: not Natalia, not Bellatrix), following them
            Material m = GfxAssets.Disc(false); if (m == null) return;
            var root = new GameObject("Contact19"); root.transform.SetParent(_fx, false); _contact = root.transform; int n = 0;
            foreach (Townsperson t in FindObjectsByType<Townsperson>(FindObjectsSortMode.None))
            {
                var d = GfxAssets.Drawn("c19", t.transform, GfxAssets.FlatQuad, m);
                d.transform.localPosition = new Vector3(0f, 0.03f, 0f); d.transform.localRotation = Quaternion.identity; d.transform.localScale = new Vector3(1.1f, 1f, 1.1f);
                d.transform.SetParent(root.transform, true); _follow.Add(new KeyValuePair<Transform, Transform>(t.transform, d.transform)); n++;
            }
            _info += "contact=" + n + " ";
        }
        readonly List<KeyValuePair<Transform, Transform>> _follow = new List<KeyValuePair<Transform, Transform>>();

        void PrepHaze() { _hazeOn = true; _fogM0 = RenderSettings.fogMode; _fogD0 = RenderSettings.fogDensity; _fogE0 = RenderSettings.fogEndDistance; }
        void DoHaze()
        {
            if (_fogM0 == FogMode.Linear) RenderSettings.fogEndDistance = _fogE0 * 0.8f; else RenderSettings.fogDensity = _fogD0 * 1.35f;
        }
        void UndoHaze() { RenderSettings.fogEndDistance = _fogE0; RenderSettings.fogDensity = _fogD0; }

        // ---------- groups ----------

        Mesh Quad(Color c)
        {
            var m = new Mesh { name = "g19_quad" };
            m.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.colors = new[] { c, c, c, c }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.bounds = new Bounds(Vector3.zero, new Vector3(1, 1, 0.1f));
            return m;
        }

        Transform Card(string name, Material mat, Color c, Vector3 pos, Vector2 size, bool face)
        {
            var g = new GameObject(name); g.transform.SetParent(_fx, false); g.transform.position = pos; g.transform.localScale = new Vector3(size.x, size.y, 1f);
            g.AddComponent<MeshFilter>().sharedMesh = Quad(c);
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (face) _facers.Add(g.transform);
            return g.transform;
        }

        void BuildShafts()
        {
            if (_add == null) return;
            // soft slanted cards between the building rows, lit side toward the sun; additive, faint. Positions are over the plaza and the two streets she walks.
            float[,] at = { { -14, 4 }, { -4, 11 }, { 6, 2 }, { 16, 8 }, { -26, -6 }, { 26, -4 }, { 0, -12 } };
            Color c = new Color(1.0f, 0.88f, 0.62f, 0.10f);
            for (int i = 0; i < at.GetLength(0); i++)
            {
                var t = Card("Shaft" + i, _add, c, new Vector3(at[i, 0], 7.5f, at[i, 1]), new Vector2(3.2f, 15f), true);
                t.gameObject.AddComponent<SlantTag>().tilt = (i % 2 == 0 ? 1f : -1f) * (8f + i * 2f);
            }
            _info += "shafts=" + at.GetLength(0) + " ";
        }
        sealed class SlantTag : MonoBehaviour { public float tilt; }

        void BuildClouds()
        {
            if (_alpha == null) return;
            // three bands of broad soft puffs high over and beyond the town, drifting slowly east; wrap round at the far edge
            var rnd = new System.Random(19);
            for (int band = 0; band < 3; band++)
                for (int i = 0; i < 9; i++)
                {
                    float x = -140f + (float)rnd.NextDouble() * 280f, z = -20f + band * 55f + (float)rnd.NextDouble() * 30f + 30f;
                    float h = 70f + band * 18f + (float)rnd.NextDouble() * 10f;
                    float a = 0.55f - band * 0.12f;
                    Color c = Color.Lerp(new Color(1f, 1f, 1f, a), new Color(0.86f, 0.92f, 1f, a), band / 2f);
                    var t = Card("Cloud" + band + "_" + i, _alpha, c, new Vector3(x, h, z), new Vector2(45f + (float)rnd.NextDouble() * 35f, 11f + band * 3f), true);
                    _clouds.Add(t); _cloudHome.Add(new Vector3(0.6f + band * 0.4f, 0, 0));
                }
            _info += "clouds=" + _clouds.Count + " ";
        }

        void BuildSmoke()
        {
            if (_alpha == null) return;
            // chimney smoke from the roofs of the south-row houses (the town names them Fade12_House_South_nn): one slow particle system at each of six roofs
            int n = 0;
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (n >= 6) break;
                if (r.gameObject.scene != gameObject.scene || !r.gameObject.name.StartsWith("Fade12_House_South", StringComparison.Ordinal)) continue;
                Bounds b = r.bounds; if (b.size.x > 14f) continue;
                Vector3 p = new Vector3(b.center.x + b.extents.x * 0.35f, b.max.y + 0.1f, b.center.z);
                var g = new GameObject("Smoke" + n); g.transform.SetParent(_fx, false); g.transform.position = p;
                var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main; main.loop = true; main.playOnAwake = true; main.prewarm = true; main.startLifetime = 7f; main.startSpeed = 0.35f; main.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
                main.startColor = new Color(0.82f, 0.82f, 0.85f, 0.38f); main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 24;
                var em = ps.emission; em.rateOverTime = 3f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6f; sh.radius = 0.12f; sh.rotation = new Vector3(-90f, 0f, 0f);
                var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(0.25f, 0.55f); vel.y = new ParticleSystem.MinMaxCurve(0.15f, 0.25f); vel.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.4f), new Keyframe(1, 2.6f)));
                var col = ps.colorOverLifetime; col.enabled = true;
                var grad = new Gradient(); grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
                col.color = grad;
                var pr = g.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = _alpha; pr.renderMode = ParticleSystemRenderMode.Billboard; pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false;
                pr.lightProbeUsage = LightProbeUsage.Off; pr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                ps.Play(); n++;
            }
            _info += "smoke=" + n + " ";
        }

        void BuildBirds()
        {
            if (_flat == null) return;
            Material m = new Material(_flat) { name = "g19_bird" }; try { m.SetColor("_Color", new Color(0.10f, 0.10f, 0.13f, 1f)); } catch (Exception) { }
            var wing = new Mesh { name = "g19_wing" };
            wing.vertices = new[] { new Vector3(0, 0, 0.12f), new Vector3(0, 0, -0.12f), new Vector3(0.55f, 0.02f, -0.02f) };
            wing.triangles = new[] { 0, 1, 2, 2, 1, 0 }; wing.RecalculateNormals(); wing.bounds = new Bounds(new Vector3(0.3f, 0, 0), new Vector3(0.7f, 0.2f, 0.4f));
            var rnd = new System.Random(7);
            for (int i = 0; i < 8; i++)
            {
                var b = new Bird { r = 14f + i * 2.5f, h = 20f + (float)rnd.NextDouble() * 8f, sp = 3.2f + (float)rnd.NextDouble(), ph = (float)rnd.NextDouble() * 6.28f, c = new Vector2(-4f, 2f) };
                var body = new GameObject("Bird" + i); body.transform.SetParent(_fx, false);
                b.body = body.transform; body.transform.localScale = Vector3.one * 1.8f;
                b.wl = Wing(body.transform, wing, m, 1f); b.wr = Wing(body.transform, wing, m, -1f);
                _birds.Add(b);
            }
            _info += "birds=" + _birds.Count + " ";
        }
        static Transform Wing(Transform parent, Mesh mesh, Material m, float side)
        {
            var g = new GameObject(side > 0 ? "WL" : "WR"); g.transform.SetParent(parent, false); g.transform.localScale = new Vector3(side, 1f, 1f);
            g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return g.transform;
        }

        void BuildSkyline()
        {
            if (_flat == null) return;
            // three rings of block silhouettes with roofs, chimneys and a few lit windows, outside the walkable box (x -58..50, z -33..25). Flat colours, fogged by the scene's own fog,
            // so the far rings melt into the haze. One mesh per ring.
            float[] dist = { 70f, 105f, 150f }; float[] tall = { 16f, 26f, 40f };
            Color[] col = { new Color(0.50f, 0.56f, 0.62f), new Color(0.58f, 0.65f, 0.73f), new Color(0.68f, 0.75f, 0.83f) };
            var rnd = new System.Random(1919);
            for (int ring = 0; ring < 3; ring++)
            {
                var verts = new List<Vector3>(); var tris = new List<int>();
                // the ring is a rectangle round the town centre; walk along its four sides
                float x0 = -4f - 54f - dist[ring], x1 = -4f + 54f + dist[ring], z0 = -4f - 29f - dist[ring], z1 = -4f + 29f + dist[ring];
                for (int side = 0; side < 4; side++)
                {
                    float a = side % 2 == 0 ? x0 : z0, b = side % 2 == 0 ? x1 : z1, p = 0f;
                    float pos = a;
                    while (pos < b)
                    {
                        float w = 7f + (float)rnd.NextDouble() * 12f, h = tall[ring] * (0.45f + (float)rnd.NextDouble() * 0.75f), d = 8f + (float)rnd.NextDouble() * 6f;
                        if (rnd.NextDouble() < 0.12) h *= 1.5f;
                        Vector3 c = side == 0 ? new Vector3(pos + w / 2, 0, z1) : side == 1 ? new Vector3(x1, 0, pos + w / 2) : side == 2 ? new Vector3(pos + w / 2, 0, z0) : new Vector3(x0, 0, pos + w / 2);
                        bool alongX = side % 2 == 0;
                        Vector3 ext = alongX ? new Vector3(w / 2, h, d / 2) : new Vector3(d / 2, h, w / 2);
                        AddBox(verts, tris, c, ext, -3f);
                        if (rnd.NextDouble() < 0.5) AddBox(verts, tris, c + new Vector3(alongX ? w * 0.2f : 0, h, alongX ? 0 : w * 0.2f), new Vector3(0.7f, 2.2f + (float)rnd.NextDouble() * 2f, 0.7f), 0f);   // chimney
                        pos += w + (float)rnd.NextDouble() * 4f; p += 1f;
                    }
                }
                var mesh = new Mesh { name = "g19_skyline" + ring, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.RecalculateBounds();
                var mat = new Material(_flat) { name = "g19_sky" + ring }; mat.SetColor("_Color", col[ring]);
                var g = new GameObject("Skyline" + ring); g.transform.SetParent(_fx, false);
                g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            _info += "skyline=3 ";
        }
        static void AddBox(List<Vector3> v, List<int> t, Vector3 c, Vector3 e, float baseY)
        {
            // an open-bottom box from y=baseY to y=c.y+e.y*(top); here e.y is the height
            float y0 = baseY + c.y, y1 = c.y + e.y; int o = v.Count;
            Vector3[] p = { new Vector3(c.x - e.x, y0, c.z - e.z), new Vector3(c.x + e.x, y0, c.z - e.z), new Vector3(c.x + e.x, y0, c.z + e.z), new Vector3(c.x - e.x, y0, c.z + e.z),
                            new Vector3(c.x - e.x, y1, c.z - e.z), new Vector3(c.x + e.x, y1, c.z - e.z), new Vector3(c.x + e.x, y1, c.z + e.z), new Vector3(c.x - e.x, y1, c.z + e.z) };
            v.AddRange(p);
            int[][] f = { new[] { 0, 4, 5, 1 }, new[] { 1, 5, 6, 2 }, new[] { 2, 6, 7, 3 }, new[] { 3, 7, 4, 0 }, new[] { 4, 7, 6, 5 } };
            foreach (var q in f) { t.Add(o + q[0]); t.Add(o + q[1]); t.Add(o + q[2]); t.Add(o + q[0]); t.Add(o + q[2]); t.Add(o + q[3]); t.Add(o + q[0]); t.Add(o + q[2]); t.Add(o + q[1]); t.Add(o + q[0]); t.Add(o + q[3]); t.Add(o + q[2]); }
        }

        void BuildPost()
        {
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = prof.Add<Bloom>(true); bloom.intensity.Override(0.55f); bloom.threshold.Override(0.9f); bloom.scatter.Override(0.65f); bloom.tint.Override(new Color(1f, 0.86f, 0.62f));
            var vig = prof.Add<Vignette>(true); vig.intensity.Override(0.16f); vig.smoothness.Override(0.5f);
            var g = new GameObject("Post19"); g.transform.SetParent(transform, false);
            _vol = g.AddComponent<Volume>(); _vol.isGlobal = true; _vol.priority = 50f; _vol.weight = 0.65f; _vol.sharedProfile = prof;
            _info += "post=1 ";
        }

        // ---------- per frame ----------

        void LateUpdate()
        {
            if (_lite != LiteLevel.On) ApplyLite();
            if (_lite) return;
            if (_cam == null) { _cam = Camera.main; if (_cam == null) return; }
            for (int i = 0; i < _follow.Count; i++)
            {
                var kv = _follow[i]; if (kv.Key == null || kv.Value == null) continue;
                Vector3 p = kv.Key.position; kv.Value.position = new Vector3(p.x, p.y + 0.03f, p.z);
            }
            float t = Time.time;
            Vector3 cp = _cam.transform.position;
            for (int i = 0; i < _facers.Count; i++)
            {
                Transform f = _facers[i]; if (f == null) continue;
                Vector3 d = f.position - cp; d.y = 0f; if (d.sqrMagnitude < 1e-4f) continue;
                var tag = f.GetComponent<SlantTag>();
                f.rotation = Quaternion.LookRotation(d.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, tag != null ? tag.tilt : 0f);
                if (tag != null) { var c = f.GetComponent<MeshFilter>(); }
            }
            for (int i = 0; i < _clouds.Count; i++)
            {
                Transform c = _clouds[i]; if (c == null) continue;
                Vector3 p = c.position; p.x += _cloudHome[i].x * Time.deltaTime; if (p.x > 150f) p.x = -150f; c.position = p;
            }
            for (int i = 0; i < _birds.Count; i++)
            {
                Bird b = _birds[i]; float a = t * b.sp / Mathf.Max(1f, b.r) + b.ph;
                Vector3 p = new Vector3(b.c.x + Mathf.Cos(a) * b.r, b.h + Mathf.Sin(a * 2.3f) * 1.2f, b.c.y + Mathf.Sin(a) * b.r * 0.7f);
                b.body.position = p; b.body.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a) * 0.7f), Vector3.up);
                float fl = Mathf.Sin(t * 9f + b.ph * 5f) * 38f; b.wl.localRotation = Quaternion.Euler(0, 0, fl); b.wr.localRotation = Quaternion.Euler(0, 0, -fl);
            }
            if (_fogOn && RenderSettings.fog)
            {
                Color now = RenderSettings.fogColor;
                if (now != _fogMine) { _fogSeen = now; _fogMine = Color.Lerp(now, now * Cool, 0.6f); _fogMine.a = 1f; RenderSettings.fogColor = _fogMine; }
            }
        }

        void OnDestroy() { if (_hazeOn) UndoHaze(); if (_fogOn && RenderSettings.fogColor == _fogMine) RenderSettings.fogColor = _fogSeen; }
    }
}
