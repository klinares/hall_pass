using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using WorldTour.World.Graphics;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// GFX19G: the Standard tier's extra looks inside her home (scene Home12), all made in code when a room is first shown and all visual only: warm bulb glow and a pool of
    /// light on the floor, a soft light spill and a little dust in the air at each window, and the porch lantern's glow and daylight through the street door. The Lite level
    /// builds none of them. Switch: Town19Fx.Gfx19Default ("off" builds nothing; a test URL ?wt_test&amp;gfx19=on still does), ?gfx19off=hglow,hdust,hdoor (the home already has its own bloom, so no post here).
    /// </summary>
    public sealed class Home19Fx : MonoBehaviour
    {
        static bool Enabled()
        {
            if (Town19Fx.Gfx19Default == "on") return true;
            string u = Application.absoluteURL ?? "";
            return u.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0 && u.IndexOf("gfx19=on", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded; }

        static void OnLoaded(Scene s, LoadSceneMode mode)
        {
            if (s.name != "Home12" || !Enabled()) return;
            var g = new GameObject("Home19Fx");
            SceneManager.MoveGameObjectToScene(g, s);
            g.AddComponent<Home19Fx>();
        }

        string _off = "";
        bool Has(string group) { return _off.IndexOf(group, StringComparison.Ordinal) < 0; }
        Material _add, _alpha, _disc;
        Camera _cam; bool _lite; int _tick;
        readonly HashSet<int> _built = new HashSet<int>();
        readonly List<Transform> _facers = new List<Transform>();
        readonly List<Transform> _roots = new List<Transform>();
        class Contact { public Transform piece, disc; }
        readonly Dictionary<Transform, Contact> _contacts = new Dictionary<Transform, Contact>();
        Transform _contactRoot;
        int _nGlow, _nWin, _nDust;

        void Start()
        {
            string u = Application.absoluteURL ?? ""; int i = u.IndexOf("gfx19off=", StringComparison.Ordinal);
            if (i >= 0) { _off = u.Substring(i + 9); int e = _off.IndexOfAny(new[] { '&', '#' }); if (e >= 0) _off = _off.Substring(0, e); }
            Material dot = GfxAssets.Mat(GfxAssets.Dot);
            if (dot != null)
            {
                _add = new Material(dot) { name = "g19h_add" }; _add.SetFloat("_SrcBlend", 1f); _add.SetFloat("_DstBlend", 1f);
                _alpha = new Material(dot) { name = "g19h_alpha" }; _alpha.SetFloat("_SrcBlend", 5f); _alpha.SetFloat("_DstBlend", 10f);
            }
            _disc = GfxAssets.Disc(false);
            _lite = LiteLevel.On;
            Debug.Log("WT_GFX19 home on off=[" + _off + "]");
        }

        static Mesh Quad(Color top, Color bottom)
        {
            var m = new Mesh { name = "g19h_quad" };
            m.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.colors = new[] { bottom, bottom, top, top }; m.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 }; m.bounds = new Bounds(Vector3.zero, new Vector3(1, 1, 0.1f));
            return m;
        }

        Transform Card(Transform parent, string name, Material mat, Color top, Color bottom, Vector3 pos, Vector2 size, bool face)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.position = pos; g.transform.localScale = new Vector3(size.x, size.y, 1f);
            g.AddComponent<MeshFilter>().sharedMesh = Quad(top, bottom);
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (face) _facers.Add(g.transform);
            return g.transform;
        }

        void Update()
        {
            if (_lite != LiteLevel.On) { _lite = LiteLevel.On; foreach (var r in _roots) if (r != null) r.gameObject.SetActive(!_lite); if (_contactRoot != null) _contactRoot.gameObject.SetActive(!_lite); }
            if (_lite || _add == null) return;
            if (_cam == null) _cam = Camera.main;
            if (++_tick % 15 == 1) Poll();
            if (_cam == null) return;
            Vector3 cp = _cam.transform.position;
            for (int i = 0; i < _facers.Count; i++)
            {
                Transform f = _facers[i]; if (f == null || !f.gameObject.activeInHierarchy) continue;
                f.rotation = _cam.transform.rotation;
            }
            foreach (var kv in _contacts)
            {
                Contact c = kv.Value; if (c.piece == null || c.disc == null) continue;
                Vector3 p = c.piece.position; c.disc.position = new Vector3(p.x, 0.035f, p.z);
            }
        }

        void Poll()
        {
            GameObject world = GameObject.Find("World"); Transform rooms = world != null ? world.transform.Find("Rooms") : null;
            if (rooms != null)
                for (int i = 0; i < rooms.childCount; i++)
                {
                    Transform s = rooms.GetChild(i);
                    if (!s.gameObject.activeInHierarchy || _built.Contains(s.GetInstanceID())) continue;
                    _built.Add(s.GetInstanceID()); BuildRoom(s);
                }
        }

        static Bounds Union(Transform t)
        {
            Bounds b = new Bounds(t.position, Vector3.zero); bool first = true;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true)) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            return b;
        }

        void BuildRoom(Transform space)
        {
            var root = new GameObject("Fx19_" + space.name).transform; root.SetParent(space, false); _roots.Add(root);
            Bounds rb = Union(space); Vector3 centre = new Vector3(rb.center.x, 0f, rb.center.z);
            string log = "WT_GFX19H room=" + space.name + " bounds=" + rb.center.ToString("F1") + "/" + rb.size.ToString("F1");
            // the pendant bulb
            Transform bulb = space.Find("PendantBulb");
            if (bulb != null && Has("hglow"))
            {
                Bounds b = Union(bulb); Vector3 bp = b.center;
                var pool = Card(root, "FloorPool", _add, new Color(1f, 0.74f, 0.42f, 0.022f), new Color(1f, 0.74f, 0.42f, 0.022f), new Vector3(bp.x, 0.04f, bp.z), new Vector2(4.5f, 4.5f), false);
                pool.rotation = Quaternion.Euler(90f, 0f, 0f); _nGlow++;
                log += " bulb=" + bp.ToString("F1");
            }
            // the porch lantern outside the street door
            Transform lan = space.Find("StreetDoorGlow");
            if (lan != null && Has("hglow"))
            {
                Bounds lb = Union(lan);
                Card(root, "LanternGlow", _add, new Color(1f, 0.8f, 0.5f, 0.2f), new Color(1f, 0.8f, 0.5f, 0.2f), lb.center, new Vector2(0.85f, 0.85f), true); _nGlow++;
                log += " lantern=" + lb.center.ToString("F1");
            }
            // daylight through the street door: a slanted spill on the floor and a little dust in it
            Transform sd = space.Find("StreetDoor");
            if (sd != null && Has("hdoor"))
            {
                Bounds db = Union(sd); log += " door=" + db.center.ToString("F1") + "/" + db.size.ToString("F1");
                Vector3 a = new Vector3(db.center.x, 0.05f, db.center.z + 0.2f), c = a + new Vector3(0.6f, 0f, 3.6f);
                var sp = Card(root, "DoorSpill", _add, new Color(1f, 0.9f, 0.66f, 0f), new Color(1f, 0.9f, 0.66f, 0.06f), (a + c) * 0.5f, new Vector2(1.7f, Vector3.Distance(a, c)), false);
                sp.rotation = Quaternion.Euler(90f, Mathf.Atan2(c.x - a.x, c.z - a.z) * Mathf.Rad2Deg, 0f);
                if (Has("hdust")) MakeDust(root, a + new Vector3(0.3f, 1.1f, 1.8f), new Vector3(1.4f, 1.8f, 3.2f)); _nWin++;
            }
            Debug.Log(log + " glow=" + _nGlow + " win=" + _nWin + " dust=" + _nDust);
            int nr = 0, nl = 0, ns = 0; var mats = new HashSet<Material>();
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.enabled && r.gameObject.activeInHierarchy) { nr++; foreach (var m in r.sharedMaterials) if (m != null) mats.Add(m); }
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.enabled && l.gameObject.activeInHierarchy) { nl++; if (l.shadows != LightShadows.None) ns++; }
            Debug.Log("WT_GFX19H stats renderers=" + nr + " materials=" + mats.Count + " lights=" + nl + " shadowLights=" + ns);
        }

        void MakeDust(Transform root, Vector3 pos, Vector3 box)
        {
            var g = new GameObject("Dust"); g.transform.SetParent(root, false); g.transform.position = pos;
            var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.prewarm = true; main.startLifetime = 7f; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.026f);
            main.startColor = new Color(1f, 0.95f, 0.8f, 0.45f); main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 20;
            var em = ps.emission; em.rateOverTime = 3f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f); vel.y = new ParticleSystem.MinMaxCurve(-0.04f, 0.02f); vel.z = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
            var cl = ps.colorOverLifetime; cl.enabled = true; var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            cl.color = grad;
            var pr = g.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = _add; pr.renderMode = ParticleSystemRenderMode.Billboard; pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false;
            pr.lightProbeUsage = LightProbeUsage.Off; pr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            ps.Play(); _nDust++;
        }

        void PollPieces()
        {
            if (_disc == null) return;
            if (_contactRoot == null) { _contactRoot = new GameObject("Contact19").transform; _contactRoot.SetParent(transform, false); }
            foreach (GameObject go in gameObject.scene.GetRootGameObjects())
            {
                if (go.GetComponent("HomeView") == null) continue;
                Transform t = go.transform; if (_contacts.ContainsKey(t)) continue;
                Bounds b = Union(t); float s = Mathf.Max(0.5f, Mathf.Max(b.size.x, b.size.z) * 1.15f);
                var d = GfxAssets.Drawn("c19h", _contactRoot, GfxAssets.FlatQuad, _disc);
                d.transform.rotation = Quaternion.identity; d.transform.localScale = new Vector3(s, 1f, s);
                _contacts[t] = new Contact { piece = t, disc = d.transform };
            }
        }
    }
}
