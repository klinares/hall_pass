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
            if (Has("halo")) BuildHalos();
            if (Has("fogband")) BuildFogBand();
            if (Has("park")) BuildPark();
            if (Url.IndexOf("gfx19pshadow=1", StringComparison.Ordinal) >= 0 && Has("pshadow") && !LiteLevel.On) BuildPShadow(); // GFX19H: opt-in only, it did not raise park fps
            {   // GFX19H experiment switches: ?gfx19sd=<metres> sets the URP shadow distance, ?gfx19nosh=1 turns the sun shadow off, ?gfx19casc=<1..4>
                int q = Url.IndexOf("gfx19sd=", StringComparison.Ordinal); var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                float v; if (q >= 0 && urp != null) { string t = Url.Substring(q + 8); int e = t.IndexOfAny(new[] { '&', '#' }); if (e >= 0) t = t.Substring(0, e); if (float.TryParse(t, out v)) urp.shadowDistance = v; }
                q = Url.IndexOf("gfx19casc=", StringComparison.Ordinal); if (q >= 0 && urp != null) { int c; if (int.TryParse(Url.Substring(q + 10, 1), out c)) urp.shadowCascadeCount = c; }
                if (Url.IndexOf("gfx19nosh=1", StringComparison.Ordinal) >= 0) foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) l.shadows = LightShadows.None;
                q = Url.IndexOf("gfx19rs=", StringComparison.Ordinal); if (q >= 0 && urp != null) { float rs; if (float.TryParse(Url.Substring(q + 8, 3), out rs)) urp.renderScale = rs; }
                if (Url.IndexOf("gfx19noskin=1", StringComparison.Ordinal) >= 0) foreach (var sm in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)) sm.enabled = false;
                if (Url.IndexOf("gfx19nops=1", StringComparison.Ordinal) >= 0) foreach (var ps in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.gameObject.SetActive(false);
                if (Url.IndexOf("gfx19noanim=1", StringComparison.Ordinal) >= 0) foreach (var an in FindObjectsByType<Animator>(FindObjectsSortMode.None)) an.enabled = false;
                if (urp != null) _info += " shadowDist=" + urp.shadowDistance + " casc=" + urp.shadowCascadeCount;
            }
            _smokePending = Has("wisps");
            _fogOn = Has("haze");
            if (_fogOn) PrepHaze();
            Debug.Log("WT_GFX19 on off=[" + _off + "] " + _info);
            if (Url.IndexOf("gfx19stats", StringComparison.Ordinal) >= 0)
            {
                // GFX19G: where the frame goes: renderers, materials, lights, shadow casters, particle systems of the hub
                int nr = 0, ns = 0, np = 0, nl = 0, nsl = 0, tris = 0; var mats = new HashSet<Material>();
                foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue; nr++; if (r.shadowCastingMode != ShadowCastingMode.Off) ns++;
                    foreach (Material m in r.sharedMaterials) if (m != null) mats.Add(m);
                    var mf = r.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
                }
                np = FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length;
                foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.enabled && l.gameObject.activeInHierarchy) { nl++; if (l.shadows != LightShadows.None) nsl++; }
                Debug.Log("WT_GFX19STATS renderers=" + nr + " shadowCasters=" + ns + " materials=" + mats.Count + " tris=" + tris + " particleSystems=" + np + " lights=" + nl + " shadowLights=" + nsl + " shadowDist=" + QualitySettings.shadowDistance + " pixelLights=" + QualitySettings.pixelLightCount + " res=" + Screen.width + "x" + Screen.height);
            }
            if (Url.IndexOf("gfx19casters", StringComparison.Ordinal) >= 0)
            {
                // GFX19H: shadow casters by name prefix (digits and Clone stripped): count, mean longest bounds side, how many near the park
                var cnt = new Dictionary<string, int>(); var sz = new Dictionary<string, float>(); var np2 = new Dictionary<string, int>();
                foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy || r.shadowCastingMode == ShadowCastingMode.Off) continue;
                    string k = r.gameObject.name; int c0 = k.IndexOf("(Clone", StringComparison.Ordinal); if (c0 > 0) k = k.Substring(0, c0);
                    k = k.TrimEnd('0','1','2','3','4','5','6','7','8','9','_',' ','.');
                    Bounds b = r.bounds; float m = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    int c; cnt.TryGetValue(k, out c); cnt[k] = c + 1; float f; sz.TryGetValue(k, out f); sz[k] = f + m;
                    if (Mathf.Abs(b.center.x + 27f) < 22f && Mathf.Abs(b.center.z + 10f) < 18f) { np2.TryGetValue(k, out c); np2[k] = c + 1; }
                }
                var keys = new List<string>(cnt.Keys); keys.Sort((x, y) => cnt[y].CompareTo(cnt[x]));
                foreach (string k in keys) { int c; np2.TryGetValue(k, out c); Debug.Log("WT_GFX19CASTER " + k + " n=" + cnt[k] + " park=" + c + " meanSize=" + (sz[k] / cnt[k]).ToString("F2")); }
            }
            if (Url.IndexOf("gfx19dump", StringComparison.Ordinal) >= 0) Dump();
            Town19Diag.Run(Url, transform); // GFX19I: test-URL diagnostics (?gfx19prof, ?gfx19mb, ?gfx19dis)
            if (Has("pcpu") && !LiteLevel.On) Town19Cpu.Run(Url, transform); // GFX19I: figures skinning/animation load (group pcpu)
            ApplyLite();
        }

        void Dump()
        {
            // GFX19D: one line per material name: renderer count, sum of the bounds sizes, first renderer's name/centre/size
            var d = new Dictionary<string, string>(); var cnt = new Dictionary<string, int>();
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != gameObject.scene) continue;
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null) continue; string k = m.name; int c; cnt.TryGetValue(k, out c); cnt[k] = c + 1;
                    if (!d.ContainsKey(k)) { Bounds b = r.bounds; d[k] = r.gameObject.name + " c=" + b.center.ToString("F1") + " s=" + b.size.ToString("F1") + " shader=" + m.shader.name; }
                }
            }
            foreach (var kv in d) Debug.Log("WT_GFX19DUMP mat=" + kv.Key + " n=" + cnt[kv.Key] + " first=" + kv.Value);
            Debug.Log("WT_GFX19DUMP fog=" + RenderSettings.fog + " mode=" + RenderSettings.fogMode + " dens=" + RenderSettings.fogDensity + " end=" + RenderSettings.fogEndDistance + " col=" + RenderSettings.fogColor + " amb=" + RenderSettings.ambientMode);
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.gameObject.scene == gameObject.scene && l.type == LightType.Directional) Debug.Log("WT_GFX19DUMP dirlight int=" + l.intensity + " col=" + l.color + " rot=" + l.transform.eulerAngles);
            int nl = 0; foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type != LightType.Directional) nl++;
            Debug.Log("WT_GFX19DUMP pointlights=" + nl);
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
                    if (w.HasProperty("_Smoothness")) w.SetFloat("_Smoothness", 0.8f);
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
            _probe.resolution = 64; _probe.size = new Vector3(116f, 20f, 62f); _probe.boxProjection = true; _probe.intensity = 1.3f; _probe.hdr = false; _probe.cullingMask = ~0;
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


        // ---------- GFX19D: what shows from the orbit views ----------
        ParticleSystem _halo; ParticleSystem.Particle[] _haloArr; readonly List<Renderer> _lampR = new List<Renderer>(); readonly List<Material> _lampMat = new List<Material>(); MaterialPropertyBlock _lampMpb; int _hf; Transform _fogRing; Mesh _fogMesh; Color _fogRingCol; bool _smokePending; int _smokeTry;

        void BuildHalos()
        {
            // a warm soft glow round every street lamp's lantern: one particle system, one draw call, particles that never die and never move (billboards face the camera at any orbit angle)
            if (_add == null) return;
            var pts = new List<Vector3>();
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != gameObject.scene || !r.gameObject.name.StartsWith("Fade12_Lamp", StringComparison.Ordinal)) continue;
                Bounds b = r.bounds; if (b.size.y < 2f || b.size.x > 3f) continue;
                pts.Add(new Vector3(b.center.x, b.max.y - 0.35f, b.center.z)); _lampR.Add(r); _lampMat.Add(r.sharedMaterial);
            }
            if (pts.Count == 0) return;
            var g = new GameObject("Halo19"); g.transform.SetParent(_fx, false);
            var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.playOnAwake = false; main.startLifetime = 1e6f; main.startSpeed = 0f; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = pts.Count + 8;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var pr = g.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = _add; pr.maxParticleSize = 0.045f; pr.renderMode = ParticleSystemRenderMode.Billboard; pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false;
            pr.lightProbeUsage = LightProbeUsage.Off; pr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            ps.Play();
            var arr = new ParticleSystem.Particle[pts.Count];
            for (int i = 0; i < arr.Length; i++)
            {
                arr[i].position = pts[i]; arr[i].startLifetime = 1e6f; arr[i].remainingLifetime = 1e6f;
                arr[i].startSize = 2.2f; arr[i].startColor = new Color(1f, 0.78f, 0.46f, 0.5f);
            }
            ps.SetParticles(arr, arr.Length); _halo = ps; _haloArr = arr;
            _info += "halo=" + arr.Length + " ";
        }

        /// <summary>GFX19E: a lamp the camera's occluder fade has ghosted (twin material, shadows only, or switched off) takes its glow with it, in step with the fade's alpha.</summary>
        float LampGlow(int i)
        {
            Renderer r = _lampR[i]; if (r == null || !r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) return 0f;
            if (i < _lampMat.Count && r.sharedMaterial != _lampMat[i])
            {
                if (_lampMpb == null) _lampMpb = new MaterialPropertyBlock();
                r.GetPropertyBlock(_lampMpb, 0);
                return _lampMpb.isEmpty ? 0f : 0.5f * Mathf.Clamp01(_lampMpb.GetColor("_BaseColor").a);
            }
            return 0.5f;
        }

        void BuildFogBand()
        {
            // a low ground-fog wall round the town, far out: hides the bare horizon (where the flat ground meets the sky) and softens the hills. Vertex alpha fades to nothing at the top.
            if (_alpha == null) return;
            const int N = 48; float R = 105f, H = 34f; Vector3 c = new Vector3(0f, 0f, 8f);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= N; i++)
            {
                float a = i * Mathf.PI * 2f / N; var d = new Vector3(Mathf.Cos(a) * R * 1.25f, 0f, Mathf.Sin(a) * R);
                v.Add(c + d + Vector3.down * 1f); v.Add(c + d + Vector3.up * H); uv.Add(new Vector2(.5f, .5f)); uv.Add(new Vector2(.5f, .5f));
            }
            for (int i = 0; i < N; i++)
            {
                int o = i * 2; t.AddRange(new[] { o, o + 1, o + 3, o, o + 3, o + 2, o, o + 3, o + 1, o, o + 2, o + 3 });
            }
            _fogMesh = new Mesh { name = "g19_fogband" }; _fogMesh.SetVertices(v); _fogMesh.SetUVs(0, uv); _fogMesh.SetTriangles(t, 0); _fogMesh.bounds = new Bounds(c, new Vector3(R * 3f, H * 2f, R * 3f));
            var g = new GameObject("FogBand19"); g.transform.SetParent(_fx, false);
            g.AddComponent<MeshFilter>().sharedMesh = _fogMesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = _alpha;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _fogRing = g.transform; _fogRingCol = new Color(-1, 0, 0, 0); SetFogBandColor();
            _info += "fogband=1 ";
        }
        void SetFogBandColor()
        {
            Color f = RenderSettings.fogColor; if (f == _fogRingCol || _fogMesh == null) return; _fogRingCol = f;
            var amb = new Color[1]; RenderSettings.ambientProbe.Evaluate(new[] { Vector3.right }, amb);
            Color mix = f * 0.45f + amb[0] * 1.6f; mix.a = 1f;
            Color b = new Color(mix.r, mix.g, mix.b * 1.05f, 0.8f), top = new Color(b.r, b.g, b.b, 0f);
            int n = _fogMesh.vertexCount; var col = new Color[n];
            for (int i = 0; i < n; i++) col[i] = (i % 2 == 0) ? b : top;
            _fogMesh.colors = col;
        }

        void PollWisps()
        {
            // chimney smoke from the new chimneys that Cam360Dress puts on the south houses (its trim mesh has a cap per chimney: take the highest vertex of each 1 m cell)
            if (_smokeTry++ % 20 != 0) return; if (_smokeTry > 1200) { _smokePending = false; return; }
            var dress = GameObject.Find("Cam360Dress"); if (dress == null) return;
            var tr = dress.transform.Find("Chimneys_trim"); if (tr == null) return;
            var mf = tr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) return;
            _smokePending = false; Mesh m = mf.sharedMesh; var top = new Dictionary<long, Vector3>();
            foreach (Vector3 p in m.vertices)
            {
                long k = ((long)Mathf.RoundToInt(p.x) << 24) ^ (long)Mathf.RoundToInt(p.z); Vector3 q;
                if (!top.TryGetValue(k, out q) || p.y > q.y) top[k] = p;
            }
            int n = 0; foreach (var kv in top) { if (n >= 12) break; SmokeAt(kv.Value + Vector3.up * 0.1f, "Wisp" + n); n++; }
            _info += "wisps=" + n + " ";
        }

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


        void SmokeAt(Vector3 p, string nm)
        {
            if (_alpha == null) return;
            var g = new GameObject(nm); g.transform.SetParent(_fx, false); g.transform.position = p;
            var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.playOnAwake = true; main.prewarm = true; main.startLifetime = 9f; main.startSpeed = 0.35f; main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startColor = new Color(0.86f, 0.86f, 0.9f, 0.5f); main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 24;
            var em = ps.emission; em.rateOverTime = 2.6f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6f; sh.radius = 0.12f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(0.25f, 0.55f); vel.y = new ParticleSystem.MinMaxCurve(0.2f, 0.3f); vel.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.4f), new Keyframe(1, 2.8f)));
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient(); grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var pr = g.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = _alpha; pr.renderMode = ParticleSystemRenderMode.Billboard; pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false;
            pr.lightProbeUsage = LightProbeUsage.Off; pr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            ps.Play();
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
            var bloom = prof.Add<Bloom>(true); bloom.intensity.Override(0.95f); bloom.threshold.Override(0.8f); bloom.scatter.Override(0.7f); bloom.tint.Override(new Color(1f, 0.86f, 0.62f));
            var vig = prof.Add<Vignette>(true); vig.intensity.Override(0.22f); vig.smoothness.Override(0.5f);
            var g = new GameObject("Post19"); g.transform.SetParent(transform, false);
            _vol = g.AddComponent<Volume>(); _vol.isGlobal = true; _vol.priority = 50f; _vol.weight = 1f; _vol.sharedProfile = prof;
            _info += "post=1 ";
        }

        // ---------- GFX19F: the park (Hub12's north-west block: x -48..-6, z -24..7; pond at (-32.5,-15), fountain at (-22,-6)) ----------
        ParticleSystem ParkPs(string nm, Material mat, Vector3 pos, float life, float rate, int max, Vector2 size, Color col, ParticleSystemShapeType shape, Vector3 shapeScale, bool fade)
        {
            var g = new GameObject(nm); g.transform.SetParent(_fx, false); g.transform.position = pos;
            var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.playOnAwake = true; main.prewarm = true; main.startLifetime = life; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = col; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = max;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = shape; sh.scale = shapeScale;
            var cl = ps.colorOverLifetime; cl.enabled = true;
            var grad = new Gradient(); grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fade ? 0.3f : 0.5f), new GradientAlphaKey(0f, 1f) });
            cl.color = grad;
            var pr = g.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = mat; pr.renderMode = ParticleSystemRenderMode.Billboard; pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false;
            pr.lightProbeUsage = LightProbeUsage.Off; pr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            ps.Play(); return ps;
        }

        static readonly string[] NoShadow = { "flower", "bed_soil", "dirt", "_water", "Park_green", "Fade12_Planter", "Fade12_Post", "Fade12_Bollard", "Fade12_Bin", "Bike_", "Stroller_", "Fill_" };
        /// <summary>GFX19H: ground cover and small street furniture cast no shadow (flat flower beds, soil, grass, water, planters, posts, bollards, bins, bikes, prams, fill); trees, benches, lamps, hedges, buildings, figures keep theirs.</summary>
        void BuildPShadow()
        {
            int n = 0, nSmall = 0;
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != gameObject.scene || r.shadowCastingMode == ShadowCastingMode.Off || r is ParticleSystemRenderer) continue;
                string nm = r.gameObject.name; bool hit = false;
                if (nm.IndexOf("Hedge", StringComparison.Ordinal) < 0 && nm.IndexOf("Fill_hedge", StringComparison.Ordinal) < 0)
                    foreach (string k in NoShadow) if (nm.IndexOf(k, StringComparison.Ordinal) >= 0) { hit = true; break; }
                if (!hit) { Vector3 z = r.bounds.size; if (Mathf.Max(z.x, Mathf.Max(z.y, z.z)) < 0.5f) { hit = true; nSmall++; } }
                if (hit) { r.shadowCastingMode = ShadowCastingMode.Off; n++; }
            }
            _info += " pshadow=" + n + "(small " + nSmall + ")";
        }

        void BuildPark()
        {
            if (_alpha == null || _add == null) return;
            int nMist = 0, nGlint = 0, nPool = 0, nLeaf = 0;
            if (Has("pmist"))
            {
                // low mist over the pond and its arm, and a faint breath of spray over the fountain
                foreach (var c in new[] { new Vector3(-32.5f, 0.45f, -15f), new Vector3(-25.6f, 0.45f, -13.2f) })
                {
                    float s = c.x < -30f ? 1f : 0.55f;
                    var ps = ParkPs("PondMist" + nMist, _alpha, c, 10f, 1.1f * s, (int)(16 * s), new Vector2(2.4f, 3.6f), new Color(0.86f, 0.92f, 1f, 0.05f), ParticleSystemShapeType.Box, new Vector3(9f * s, 0.2f, 6.5f * s), true);
                    var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(0.1f, 0.25f); vel.y = new ParticleSystem.MinMaxCurve(0.02f, 0.06f); vel.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
                    nMist++;
                }
                var sp = ParkPs("FountainSpray", _alpha, new Vector3(-22f, 2.3f, -6f), 3.2f, 3.5f, 14, new Vector2(0.7f, 1.1f), new Color(0.9f, 0.95f, 1f, 0.07f), ParticleSystemShapeType.Circle, new Vector3(0.5f, 0.5f, 0.5f), true);
                var v2 = sp.velocityOverLifetime; v2.enabled = true; v2.space = ParticleSystemSimulationSpace.World; v2.y = new ParticleSystem.MinMaxCurve(0.25f, 0.45f); v2.x = new ParticleSystem.MinMaxCurve(0.05f, 0.2f); v2.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
                var sz = sp.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.5f), new Keyframe(1, 2.2f)));
                nMist++;
            }
            if (Has("glint"))
            {
                // snow glitter: tiny warm-white sparkles that swell and vanish over the park's snow
                var ps = ParkPs("SnowGlint", _add, new Vector3(-27f, 0.12f, -8.5f), 2f, 60f, 140, new Vector2(0.06f, 0.11f), new Color(1f, 0.95f, 0.85f, 0.6f), ParticleSystemShapeType.Box, new Vector3(36f, 0.05f, 24f), false);
                var main = ps.main; main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0f), new Keyframe(0.5f, 1f), new Keyframe(1, 0f)));
                nGlint++;
            }
            if (Has("ppool"))
            {
                // a warm pool of lamplight lying on the snow under each park lamp
                var cards = new List<Transform>();
                foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (r.gameObject.scene != gameObject.scene || !r.gameObject.name.StartsWith("Fade12_Lamp", StringComparison.Ordinal)) continue;
                    Bounds b = r.bounds; if (b.size.y < 2f || b.size.x > 3f) continue;
                    if (b.center.x < -49f || b.center.x > -5f || b.center.z < -25f || b.center.z > 8f) continue;
                    var t = Card("LampPool" + nPool, _add, new Color(1f, 0.74f, 0.42f, 0.055f), new Vector3(b.center.x, 0.05f, b.center.z), new Vector2(4.2f, 4.2f), false);
                    t.rotation = Quaternion.Euler(90f, 0f, 0f); nPool++;
                }
            }
            if (Has("pleaf"))
            {
                // a few leaves let go of the park trees' crowns and drift down
                foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (nLeaf >= 6) break;
                    if (r.gameObject.scene != gameObject.scene || !r.gameObject.name.StartsWith("Fade12_Tree_Park", StringComparison.Ordinal)) continue;
                    Bounds b = r.bounds; if (b.size.y < 3f) continue;
                    var ps = ParkPs("Leaves" + nLeaf, _alpha, new Vector3(b.center.x, b.max.y - 1.2f, b.center.z), 7f, 1.4f, 10, new Vector2(0.1f, 0.16f), new Color(0.55f, 0.62f, 0.22f, 0.9f), ParticleSystemShapeType.Sphere, new Vector3(Mathf.Min(2.5f, b.extents.x), 0.5f, Mathf.Min(2.5f, b.extents.z)), false);
                    var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.y = new ParticleSystem.MinMaxCurve(-0.55f, -0.3f); vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f); vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
                    nLeaf++;
                }
            }
            if (Has("pbirds") && _flat != null)
            {
                Material m = new Material(_flat) { name = "g19_pbird" }; try { m.SetColor("_Color", new Color(0.12f, 0.11f, 0.12f, 1f)); } catch (Exception) { }
                var wing = new Mesh { name = "g19_pwing" };
                wing.vertices = new[] { new Vector3(0, 0, 0.12f), new Vector3(0, 0, -0.12f), new Vector3(0.55f, 0.02f, -0.02f) };
                wing.triangles = new[] { 0, 1, 2, 2, 1, 0 }; wing.RecalculateNormals(); wing.bounds = new Bounds(new Vector3(0.3f, 0, 0), new Vector3(0.7f, 0.2f, 0.4f));
                var rnd = new System.Random(19);
                for (int i = 0; i < 6; i++)
                {
                    var b = new Bird { r = 7f + i * 2.2f, h = 8f + (float)rnd.NextDouble() * 4f, sp = 2.6f + (float)rnd.NextDouble(), ph = (float)rnd.NextDouble() * 6.28f, c = new Vector2(-27f, -8f) };
                    var body = new GameObject("ParkBird" + i); body.transform.SetParent(_fx, false); b.body = body.transform; body.transform.localScale = Vector3.one * 1.25f;
                    b.wl = Wing(body.transform, wing, m, 1f); b.wr = Wing(body.transform, wing, m, -1f); _birds.Add(b);
                }
            }
            _info += "park=mist" + nMist + ",glint" + nGlint + ",pool" + nPool + ",leaf" + nLeaf + " ";
        }

        // ---------- per frame ----------

        void LateUpdate()
        {
            if (_lite != LiteLevel.On) ApplyLite();
            if (_lite) return;
            if (_smokePending) PollWisps();
            if (_halo != null && ++_hf % 3 == 0)
            {
                // a lamp the camera has faded out (its renderer is off) takes its glow with it
                bool ch = false;
                for (int i = 0; i < _lampR.Count && i < _haloArr.Length; i++)
                {
                    float a = LampGlow(i); Color c = _haloArr[i].startColor;
                    if (Mathf.Abs(c.a * 1f - a) > 0.01f) { c.a = a; _haloArr[i].startColor = c; ch = true; }
                }
                if (ch) _halo.SetParticles(_haloArr, _haloArr.Length);
            }
            if (_fogRing != null) SetFogBandColor();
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
