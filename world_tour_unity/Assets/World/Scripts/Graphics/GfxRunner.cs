using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using WorldTour.Game.Ticket;

namespace WorldTour.World.Graphics
{
    /// <summary>
    /// Phase 11A (GFX): puts the graphics pass on every scene the game loads, with no change to the scenes or the gameplay code.
    /// It starts itself (RuntimeInitializeOnLoadMethod) as a hidden object "WorldGfx" that survives scene loads, and dresses each
    /// scene by the names the place builders already use:
    ///   - contact shadows (<see cref="BlobShadow"/>) under the Star (PlayerController), Riff (DogFollower), Crew_1..N and townspeople;
    ///   - sway on the KayKit plants: the renderers under objects named Tree, Bush, Grass, Tuft, EdgeTree, FarTree, SideTreeW/E,
    ///     TubTree, PlanterBush, PlanterTree get a WorldTour/FoliageSway copy of their own material (one copy per kit material);
    ///   - the water: renderers named Pond_Water or FountainWater get gfx_water (WorldTour/PondWater);
    ///   - falling leaves (or blossom petals) over two or more objects named Tree, unless the scene has its own root "Leaves" particle
    ///     system (the hub); fireflies over the festival field, and over the hub park at night (the hub's "SunMotes" stop at night);
    ///   - the hub (scene "Hub", or any scene with a <see cref="DayCycle"/>) runs the day cycle, lights every "Streetlight" and most
    ///     "Window" objects at night;
    ///   - confetti over the StageSpot when the ticket closes after a show (TicketScreen.Opened, then the ticket going away).
    /// Test hooks (only with ?wt_test): ?wt_time=morning|afternoon|sunset|night, ?wt_gfx=pretty|fast, and
    /// SendMessage("WorldGfx", "TestTime"|"TestGfx"|"TestConfetti", arg). Logs WT_GFX_DRESS per scene.
    /// </summary>
    public sealed class GfxRunner : MonoBehaviour
    {
        public const string ObjectName = "WorldGfx";
        public const string DressLog = "WT_GFX_DRESS";

        static readonly HashSet<string> Foliage = new HashSet<string>
        {
            "Tree", "Bush", "Grass", "Tuft", "EdgeTree", "FarTree", "SideTreeW", "SideTreeE", "TubTree", "PlanterBush", "PlanterTree",
        };
        static readonly Dictionary<string, Material> s_Sway = new Dictionary<string, Material>();
        static GfxRunner s_Instance;

        bool _test;
        bool BlobsOn { get { return _test && Query(Application.absoluteURL ?? "", "wt_blobs") == "1"; } }
        string _fixedTime;
        TicketScreen _ticket;
        bool _waitTicket;
        bool _liteBlobs;
        float _nextLitePoll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Sway.Clear(); s_Instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (s_Instance != null) return;
            var g = new GameObject(ObjectName);
            DontDestroyOnLoad(g);
            s_Instance = g.AddComponent<GfxRunner>();
        }

        void Awake()
        {
            string url = Application.absoluteURL ?? "";
            _test = url.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0;
            IpadProfile.Init(url);   // Stage 21: before the level, so an iPad starts in Lite
            GfxQuality.Init(_test ? Query(url, "wt_gfx") : null);
            _fixedTime = _test ? Query(url, "wt_time") : null;
            if (!string.IsNullOrEmpty(_fixedTime) && !GameClock.Set(_fixedTime)) Debug.LogWarning("[gfx] unknown wt_time " + _fixedTime);
            SceneManager.sceneLoaded += OnLoaded;
            TicketScreen.Opened += OnTicket;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.isLoaded) StartCoroutine(Dress(s));
            }
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            TicketScreen.Opened -= OnTicket;
        }

        void OnLoaded(Scene s, LoadSceneMode mode) { StartCoroutine(Dress(s)); }

        void OnTicket(TicketScreen t) { _ticket = t; _waitTicket = true; }

        void Update()
        {
            GfxQuality.Tick();
            GfxQuality.CheckScreen();
            if (GfxQuality.Lite)
            {
                if (!_liteBlobs)
                {
                    _liteBlobs = true;      // Lite has no sun shadows: contact shadows under her, Riff, the crew and the townspeople take over (also for places already loaded)
                    for (int i = 0; i < SceneManager.sceneCount; i++) { Scene sc = SceneManager.GetSceneAt(i); if (sc.isLoaded) StartCoroutine(AttachBlobs(sc)); }
                }
                if (Time.unscaledTime >= _nextLitePoll) { _nextLitePoll = Time.unscaledTime + 2f; GfxLite.Poll(false); }
            }
            else _liteBlobs = false;
            if (_waitTicket && (_ticket == null || !_ticket.gameObject.activeInHierarchy))
            {
                _waitTicket = false; _ticket = null;
                StartCoroutine(ShowConfetti());
            }
        }

        IEnumerator ShowConfetti()
        {
            yield return new WaitForSeconds(0.35f);       // the panel slides away first
            GameObject spot = GameObject.Find("StageSpot");
            Vector3 at = spot != null ? spot.transform.position : (Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 6f : Vector3.zero);
            Confetti.Burst(at + Vector3.up * 0.3f + Vector3.left * 1.2f, 110);
            yield return new WaitForSeconds(0.45f);
            Confetti.Burst(at + Vector3.up * 0.3f + Vector3.right * 1.2f, 110);
        }

        // ---------- dressing a scene ----------

        IEnumerator Dress(Scene scene)
        {
            yield return null;     // after the scene's own Awake and Start
            if (!scene.IsValid() || !scene.isLoaded) yield break;
            float t0 = Time.realtimeSinceStartup;
            int sway = 0, lamps = 0, windows = 0, water = 0, parts = 0;
            GameObject[] roots = scene.GetRootGameObjects();

            // contact shadows: a moment after arrival (made in the load frames they did not draw in the web build; made later they do)
            StartCoroutine(AttachBlobs(scene));

            bool hub = scene.name == "Hub" || FindFirst<DayCycle>(scene) != null;
            NightLights lights = null;
            DayCycle cycle = null;
            if (hub)
            {
                cycle = FindFirst<DayCycle>(scene);
                if (cycle == null)
                {
                    var g = new GameObject("GfxDayCycle");
                    SceneManager.MoveGameObjectToScene(g, scene);
                    lights = g.AddComponent<NightLights>();
                    cycle = g.AddComponent<DayCycle>();
                }
                else { lights = cycle.GetComponent<NightLights>(); if (lights == null) lights = cycle.gameObject.AddComponent<NightLights>(); }
                cycle.lights = lights;
            }

            int seenWindows = 0;
            var trees = new List<Renderer>();
            var edge = new List<Renderer>();
            int blossom = 0;
            var stack = new Stack<Transform>();
            foreach (var r in roots) stack.Push(r.transform);
            while (stack.Count > 0)
            {
                Transform t = stack.Pop();
                string n = t.name;
                bool leaf = false;
                if (Foliage.Contains(n))
                {
                    leaf = true;
                    int k = n.Contains("Grass") || n == "Tuft" ? 0 : (n.Contains("Bush") ? 1 : 2);
                    foreach (var rr in t.GetComponentsInChildren<Renderer>(true))
                    {
                        if (rr is ParticleSystemRenderer) continue;
                        if (SwayIt(rr, k)) sway++;
                        if (n == "Tree") { trees.Add(rr); if (rr.sharedMaterial != null && rr.sharedMaterial.name.Contains("blossom")) blossom++; }
                        if (n == "EdgeTree") edge.Add(rr);
                    }
                }
                else if (n == "Pond_Water" || n == "FountainWater")
                {
                    var pr = t.GetComponent<Renderer>();
                    Material wm = GfxAssets.Mat(GfxAssets.Water);
                    if (pr != null && wm != null) { pr.sharedMaterial = wm; water++; }
                }
                else if (hub && n == "Streetlight")
                {
                    leaf = true;
                    Bounds b;
                    if (BoundsOf(t, out b))
                    {
                        Vector3 pole = t.position;
                        Vector2 off = new Vector2(b.center.x - pole.x, b.center.z - pole.z) * 2f;
                        if (off.magnitude > Mathf.Max(b.extents.x, b.extents.z) * 2f) off = off.normalized * Mathf.Max(b.extents.x, b.extents.z) * 2f;
                        Vector3 head = new Vector3(pole.x + off.x, b.max.y - 0.3f, pole.z + off.y);
                        lights.AddLamp(t, head, 7f);
                        lamps++;
                    }
                }
                else if (hub && n == "Window")
                {
                    var wr = t.GetComponent<Renderer>();
                    // every shop window glows at night, in two warmths
                    if (wr != null) { lights.AddWindow(wr, (seenWindows++ % 3) == 0); windows++; }
                }
                if (!leaf) for (int i = 0; i < t.childCount; i++) stack.Push(t.GetChild(i));
            }
            float work = Time.realtimeSinceStartup - t0;
            yield return null;
            t0 = Time.realtimeSinceStartup;

            // particles: leaves or petals under the trees; fireflies on the festival field and the hub park at night
            Transform holder = null;
            // a scene that already has its own falling leaves (the hub: a root "Leaves" particle system) keeps them; its "SunMotes" stop at night
            bool ownLeaves = false;
            foreach (var ps in FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (ps.gameObject.scene != scene) continue;
                if (ps.name == "Leaves") ownLeaves = true;
                if (ps.name == "SunMotes" && cycle != null) cycle.dayOnly.Add(ps);
            }
            if (trees.Count >= 2)
            {
                Bounds tb = Union(trees);
                var area = new Bounds(new Vector3(tb.center.x, tb.center.y + tb.extents.y * 0.35f, tb.center.z), new Vector3(tb.size.x + 2f, tb.size.y * 0.5f, tb.size.z + 2f));
                holder = holder ?? Holder(scene);
                if (!ownLeaves)
                {
                    AmbientParticles.Create(holder, blossom * 2 >= trees.Count ? AmbientParticles.Kind.Petals : AmbientParticles.Kind.Leaves, area, true);
                    parts++;
                }
                if (hub && cycle != null)
                {
                    var low = new Bounds(new Vector3(tb.center.x, 1.4f, tb.center.z), new Vector3(tb.size.x, 2.2f, tb.size.z));
                    cycle.nightOnly.Add(AmbientParticles.Create(holder, AmbientParticles.Kind.Fireflies, low, false));
                    parts++;
                }
            }
            if (scene.name.StartsWith("Place_Festival") && edge.Count >= 2)
            {
                Bounds eb = Union(edge);
                var low = new Bounds(new Vector3(eb.center.x, 1.3f, eb.center.z), new Vector3(eb.size.x, 2f, eb.size.z));
                holder = holder ?? Holder(scene);
                AmbientParticles.Create(holder, AmbientParticles.Kind.Fireflies, low, true);
                parts++;
            }
            if (cycle != null)
            {
                cycle.Refresh(true);
                if (lights != null) lights.StartCoroutine(lights.Prewarm());
                foreach (var np in cycle.nightOnly) if (np != null) np.StartCoroutine(np.Prewarm());
            }
            GfxQuality.OnPlaceLoaded();
            if (GfxQuality.Lite) GfxLite.Poll(true);
            Debug.Log(DressLog + " scene=" + scene.name + " sway=" + sway + " water=" + water + " lamps=" + lamps + " windows=" + windows
                + " particles=" + parts + " daycycle=" + (cycle != null ? "on" : "off") + " ms=" + ((work + Time.realtimeSinceStartup - t0) * 1000f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
        }

        IEnumerator AttachBlobs(Scene scene)
        {
            // KNOWN ISSUE (11A): in the web build these discs are made and reported drawn (isVisible) but nothing shows, while the same disc made
            // later from the TestBlobs hook does show. Off until that is understood; the code stays for the fix. ?wt_test&wt_blobs=1 turns it on to debug.
            if (!BlobsOn && !GfxQuality.Lite) yield break;
            yield return new WaitForSecondsRealtime(1.2f);
            if (!scene.IsValid() || !scene.isLoaded) yield break;
            int blobs = 0;
            foreach (var pc in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
                if (pc.gameObject.scene == scene && BlobShadow.Attach(pc.transform, 1.3f)) blobs++;
            foreach (var d in FindObjectsByType<DogFollower>(FindObjectsSortMode.None))
                if (d.gameObject.scene == scene && BlobShadow.Attach(d.transform, 1.0f)) blobs++;
            foreach (var r in scene.GetRootGameObjects())
            {
                if (r.name.StartsWith("Crew_", StringComparison.Ordinal) && BlobShadow.Attach(r.transform, 1.3f)) blobs++;
                if (r.name != "Townspeople") continue;          // the hub's walkers: Townspeople/Folk_NN_<name>, root at the feet
                foreach (Transform f in r.transform)
                    if (f.name.StartsWith("Folk_", StringComparison.Ordinal) && BlobShadow.Attach(f, 1.2f)) blobs++;
            }
            Debug.Log(DressLog + " scene=" + scene.name + " blobs=" + blobs);
        }

        static Transform Holder(Scene scene)
        {
            var g = new GameObject("GfxParticles");
            SceneManager.MoveGameObjectToScene(g, scene);
            return g.transform;
        }

        static T FindFirst<T>(Scene scene) where T : Component
        {
            foreach (var c in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (c.gameObject.scene == scene) return c;
            return null;
        }

        static bool BoundsOf(Transform t, out Bounds b)
        {
            b = default;
            bool any = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return any;
        }

        static Bounds Union(List<Renderer> rs)
        {
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Count; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        /// <summary>Gives a plant renderer the sway copy of its material (kind 0 grass, 1 bush, 2 tree). False when it cannot (not a textured Lit material).</summary>
        static bool SwayIt(Renderer r, int kind)
        {
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                Material src = mats[i];
                if (src == null || !src.HasProperty("_BaseMap") || src.shader == null || src.shader.name.StartsWith("WorldTour/", StringComparison.Ordinal)) continue;
                string key = src.name + "#" + kind;
                Material v;
                if (!s_Sway.TryGetValue(key, out v) || v == null)
                {
                    Material tpl = GfxAssets.Mat(GfxAssets.Sway);
                    if (tpl == null) return false;
                    v = new Material(tpl) { name = src.name + "_sway" + kind };
                    v.SetTexture("_BaseMap", src.GetTexture("_BaseMap"));
                    v.SetTextureScale("_BaseMap", src.GetTextureScale("_BaseMap"));
                    v.SetTextureOffset("_BaseMap", src.GetTextureOffset("_BaseMap"));
                    if (src.HasProperty("_BaseColor")) v.SetColor("_BaseColor", src.GetColor("_BaseColor"));
                    if (src.HasProperty("_Smoothness")) v.SetFloat("_Smoothness", src.GetFloat("_Smoothness"));
                    // grass: short and quick; bushes: a little; trees: slow and from high up
                    v.SetFloat("_SwayHeight", kind == 0 ? 0.6f : (kind == 1 ? 1.4f : 4.5f));
                    v.SetFloat("_SwayAmount", kind == 0 ? 0.07f : (kind == 1 ? 0.05f : 0.16f));
                    v.SetFloat("_SwaySpeed", kind == 0 ? 1.7f : (kind == 1 ? 1.3f : 0.9f));
                    v.SetFloat("_Flutter", kind == 0 ? 0.015f : 0.025f);
                    s_Sway[key] = v;
                }
                mats[i] = v;
                changed = true;
            }
            if (changed) r.sharedMaterials = mats;
            return changed;
        }

        // ---------- test hooks (only with ?wt_test) ----------

        /// <summary>SendMessage("WorldGfx","TestTime","night"): fixes the time of day ("run" lets it run again).</summary>
        public void TestTime(string part)
        {
            if (!_test) return;
            if (!GameClock.Set(part)) { Debug.Log(DayCycle.Log + " unknown=" + part); return; }
            if (DayCycle.Current != null) DayCycle.Current.Refresh(true);
            else Debug.Log(DayCycle.Log + " part=" + part + " (no day cycle in this place)");
        }

        /// <summary>SendMessage("WorldGfx","TestGfx","fast"|"pretty"|"auto"): as if she chose it on the settings card.</summary>
        public void TestGfx(string level)
        {
            if (!_test) return;
            WorldTour.Game.Prefs.GraphicsPrefs.Choice = WorldTour.Game.Prefs.GraphicsPrefs.Parse(level);
        }

        /// <summary>SendMessage("WorldGfx","TestBlobs",""): logs WT_GFX_BLOBS with each contact shadow's position and whether it was drawn.</summary>
        public void TestBlobs(string unused)
        {
            if (!_test) return;
            foreach (var b in FindObjectsByType<BlobShadow>(FindObjectsSortMode.None)) Debug.Log("WT_GFX_BLOBS " + b.gameObject.scene.name + " " + b.Describe());
            if (unused != "variants") return;
            // three test discs 2 m wide in front of her: as shipped, never depth-tested, lifted 0.4 m (to tell a depth problem from a shader one)
            var pc = FindFirstObjectByType<PlayerController>();
            Material m = GfxAssets.Mat(GfxAssets.Blob);
            if (pc == null || m == null) return;
            for (int i = 0; i < 3; i++)
            {
                var mat = new Material(m) { name = "gfx_blob_test" + i };
                mat.SetColor("_Color", new Color(1f, 0.1f, 0.1f, 1f));
                // 0: under her feet, 1: beside her, 2: as a child of the GfxBlobs host beside her on the other side
                Transform parent = null;
                if (i == 2) { var host = FindFirstObjectByType<BlobShadow>(); if (host != null) parent = host.transform; }
                var g = GfxAssets.Drawn("GfxBlobTest" + i, parent, GfxAssets.FlatQuad, mat);
                g.transform.position = pc.transform.position + new Vector3(i == 0 ? 0f : (i == 1 ? 2.2f : -2.2f), 0.04f, 0f);
                g.transform.localScale = new Vector3(2f, 1f, 2f);
            }
        }

        /// <summary>SendMessage("WorldGfx","TestConfetti",""): the show's confetti, now.</summary>
        public void TestConfetti(string unused)
        {
            if (!_test) return;
            StartCoroutine(ShowConfetti());
        }

        static string Query(string url, string key)
        {
            int q = url.IndexOf('?');
            if (q < 0) return null;
            foreach (string part in url.Substring(q + 1).Split('&', '#'))
            {
                int eq = part.IndexOf('=');
                string k = eq < 0 ? part : part.Substring(0, eq);
                if (string.Equals(k, key, StringComparison.OrdinalIgnoreCase)) return eq < 0 ? "" : Uri.UnescapeDataString(part.Substring(eq + 1));
            }
            return null;
        }
    }
}
