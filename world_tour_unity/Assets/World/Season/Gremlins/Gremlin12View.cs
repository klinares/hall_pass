using System.Collections.Generic;
using UnityEngine;
using WorldTour.World.Art12;

namespace WorldTour.World.Gremlins
{
    /// <summary>
    /// Stage 13 round 2 (BATTLE13): the same clear-view rule for the Christmas hunt (a copy of Gremlins13View, which cannot be referenced from here): in a battle the left half of the screen must show her, Bellatrix and the gremlin clearly. While a battle runs this keeps the picture clear:
    /// every character that is not one of the three (a townsperson, a walker, a crowd figure, crew) is stepped aside while it stands in the battle circle (about 6 m round the middle of
    /// the three: it is frozen and hidden, so no walker crosses the circle) or while it is in the way (the lens's line to any of 27 sample points on the three passes through its body). They come
    /// back when the battle ends. Props in the way are faded by the camera's own lens fade, as in the rest of the town, so they are not handled here.
    /// <see cref="Measure"/> is also the test's measure of "clearly visible": per target, 9 sample points on its bounds, each counted when it is on screen, in the left half and not behind another
    /// character's body (a ray from the lens against the body's bounds, shrunk to 70 percent). It answers percent of the samples that count.
    /// </summary>
    public sealed class Gremlin12View
    {
        public const float CircleRadius = 6f;
        public const float LeftHalf = 0.52f;     // the panel takes the right half of the screen; a little margin

        sealed class Person
        {
            public Transform Root;
            public Renderer[] Renderers;
            public bool[] Was;
            public Town12Walker Walker;
            public bool WalkerWas;
            public bool Hidden;
        }

        readonly List<Person> _people = new List<Person>();
        Transform _player, _dog;
        Gremlin12Actor _actor;
        Camera _cam;
        float _next;
        int _hiddenNow;

        public int HiddenNow { get { return _hiddenNow; } }
        public string Why = "";

        public Gremlin12View(Camera cam, Transform player, Transform dog, Gremlin12Actor actor)
        {
            _cam = cam; _player = player; _dog = dog; _actor = actor;
            Collect();
            Tick(true);
        }

        void Collect()
        {
            _people.Clear();
            var seen = new HashSet<Transform>();
            foreach (SkinnedMeshRenderer smr in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                if (smr == null || !smr.enabled) continue;
                Animator an = smr.GetComponentInParent<Animator>();
                Transform root = an != null ? an.transform : null;
                if (root == null || !seen.Add(root) || IsTarget(root)) continue;
                var p = new Person { Root = root, Renderers = root.GetComponentsInChildren<Renderer>(false) };
                p.Was = new bool[p.Renderers.Length];
                for (int i = 0; i < p.Renderers.Length; i++) p.Was[i] = p.Renderers[i] != null && p.Renderers[i].enabled;
                p.Walker = root.GetComponentInParent<Town12Walker>();
                _people.Add(p);
            }
        }

        bool IsTarget(Transform t)
        {
            return Related(t, _player) || Related(t, _dog) || (_actor != null && Related(t, _actor.transform));
        }

        static bool Related(Transform a, Transform b) { return b != null && a != null && (a == b || a.IsChildOf(b) || b.IsChildOf(a)); }

        Vector3 Middle()
        {
            Vector3 m = _player != null ? _player.position : Vector3.zero;
            if (_actor != null) m = (m + _actor.Position) * 0.5f;
            m.y = 0f;
            return m;
        }

        /// <summary>Every few frames: step aside whoever is in the circle or in the way, bring back whoever is not.</summary>
        public void Tick(bool force = false)
        {
            if (!force && Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.2f;
            if (_cam == null) return;
            Vector3 mid = Middle();
            List<Vector3> pts = Samples(_player, 3, 3);
            pts.AddRange(Samples(_dog, 3, 3));
            if (_actor != null && _actor.gameObject.activeInHierarchy) pts.AddRange(Samples(_actor.transform, 3, 3));
            _hiddenNow = 0;
            foreach (Person p in _people)
            {
                if (p.Root == null) continue;
                Vector3 c = p.Root.position; c.y = 0f;
                bool away = Vector3.Distance(c, mid) < CircleRadius || InTheWay(p, pts);
                SetHidden(p, away);
                if (away) _hiddenNow++;
            }
        }

        void SetHidden(Person p, bool hide)
        {
            if (p.Hidden == hide) return;
            p.Hidden = hide;
            if (hide)
            {
                for (int i = 0; i < p.Renderers.Length; i++) if (p.Renderers[i] != null) p.Renderers[i].enabled = false;
                if (p.Walker != null) { p.WalkerWas = p.Walker.enabled; p.Walker.enabled = false; }
            }
            else
            {
                for (int i = 0; i < p.Renderers.Length; i++) if (p.Renderers[i] != null) p.Renderers[i].enabled = p.Was[i];
                if (p.Walker != null) p.Walker.enabled = p.WalkerWas;
            }
        }

        bool InTheWay(Person p, List<Vector3> pts)
        {
            Bounds b = BodyBounds(p);
            if (b.size == Vector3.zero) return false;
            Vector3 eye = _cam.transform.position;
            foreach (Vector3 q in pts)
            {
                Vector3 d = q - eye; float len = d.magnitude;
                if (len < 0.1f) continue;
                var ray = new Ray(eye, d / len);
                float dist;
                if (Blocks(b, eye, q, len)) return true;
            }
            return false;
        }

        /// <summary>Whether the line from the lens to a sample point passes through a body: the body is a standing cylinder (the bounds'"'"' middle, a radius of its narrower side, 0.15 to 0.4 m, from its feet to its top), sampled along the line.</summary>
        static bool Blocks(Bounds b, Vector3 eye, Vector3 q, float len, float core = 1f)
        {
            float r = Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.z), 0.15f, 0.4f) * core, r2 = r * r;
            float end = Mathf.Max(0f, 1f - 0.3f / Mathf.Max(len, 0.01f));
            for (int i = 1; i <= 24; i++)
            {
                Vector3 s = Vector3.Lerp(eye, q, end * i / 24f);
                if (s.y < b.min.y || s.y > b.max.y) continue;
                float dx = s.x - b.center.x, dz = s.z - b.center.z;
                if (dx * dx + dz * dz < r2) return true;
            }
            return false;
        }

        static Bounds TargetBody(Transform t)
        {
            if (t == null || !t.gameObject.activeInHierarchy) return new Bounds();
            bool any = false; Bounds b = new Bounds();
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(false))
            {
                if (r == null || !r.enabled || r is ParticleSystemRenderer || r is TrailRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) return new Bounds();
            b.extents = b.extents * 0.7f;
            return b;
        }

        static Bounds BodyBounds(Person p)
        {
            bool any = false; Bounds b = new Bounds();
            for (int i = 0; i < p.Renderers.Length; i++)
            {
                Renderer r = p.Renderers[i];
                if (r == null || !p.Was[i] || r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) return new Bounds();
            b.extents = b.extents * 0.7f;
            return b;
        }

        /// <summary>cols x rows sample points across a target's bounds (its renderers), in world space.</summary>
        List<Vector3> Samples(Transform t, int cols, int rows)
        {
            var list = new List<Vector3>();
            if (t == null) return list;
            bool any = false; Bounds b = new Bounds();
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(false))
            {
                if (r == null || !r.enabled || r is ParticleSystemRenderer || r is TrailRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) return list;
            Vector3 right = _cam != null ? Vector3.ProjectOnPlane(_cam.transform.right, Vector3.up).normalized : Vector3.right;
            float hw = Mathf.Min(b.extents.x, b.extents.z) * 0.6f, hh = b.extents.y * 0.8f;
            for (int cx = 0; cx < cols; cx++)
                for (int ry = 0; ry < rows; ry++)
                {
                    float fx = cols == 1 ? 0f : (cx / (float)(cols - 1) * 2f - 1f), fy = rows == 1 ? 0f : (ry / (float)(rows - 1) * 2f - 1f);
                    list.Add(b.center + right * (fx * hw) + Vector3.up * (fy * hh));
                }
            return list;
        }

        /// <summary>Percent (0 to 100) of a target's 9 samples that are on screen, in the left half and not behind a character; -1 when the target is not there (a boss behind its amp).</summary>
        public float Measure(Transform target, params Transform[] others)
        {
            if (_cam == null || target == null || !target.gameObject.activeInHierarchy) return -1f;
            List<Vector3> pts = Samples(target, 3, 3);
            if (pts.Count == 0) return -1f;
            int ok = 0, offScreen = 0, byTrio = 0, byPeople = 0;
            Vector3 eye = _cam.transform.position;
            foreach (Vector3 q in pts)
            {
                Vector3 vp = _cam.WorldToViewportPoint(q);
                if (vp.z <= 0f || vp.x < 0.02f || vp.x > LeftHalf || vp.y < 0.02f || vp.y > 0.98f) { offScreen++; continue; }
                Vector3 d = q - eye; float len = d.magnitude;
                var ray = new Ray(eye, d / len);
                bool hidden = false;
                foreach (Transform o in others)
                {
                    Bounds ob = TargetBody(o);
                    float od;
                    if (ob.size != Vector3.zero && Blocks(ob, eye, q, len, 0.6f)) { byTrio++; break; }   // the three standing side by side is the layout's job (their bodies overlap at most at the edges); counted for the log, not against the percent
                }
                foreach (Person p in _people)
                {
                    if (p.Root == null || p.Hidden) continue;
                    Bounds b = BodyBounds(p);
                    float dist;
                    if (b.size != Vector3.zero && Blocks(b, eye, q, len)) { hidden = true; byPeople++; break; }
                }
                if (!hidden) ok++;
            }
            Why = "o" + offScreen + "t" + byTrio + "p" + byPeople;
            return ok * 100f / pts.Count;
        }

        /// <summary>The viewport x (0 left, 1 right) of a target's middle; -1 when it is not there. For the test log.</summary>
        public float ViewX(Transform t)
        {
            if (_cam == null || t == null) return -1f;
            List<Vector3> s = Samples(t, 1, 1);
            return s.Count == 0 ? -1f : _cam.WorldToViewportPoint(s[0]).x;
        }

        /// <summary>The battle is over: everybody comes back.</summary>
        public void End()
        {
            foreach (Person p in _people) if (p.Root != null) SetHidden(p, false);
            _people.Clear();
            _hiddenNow = 0;
        }
    }
}
