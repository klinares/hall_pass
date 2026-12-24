using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace WorldTour.World
{
    /// <summary>
    /// LIFE1: awnings breathe, bunting and pennants flutter, the town's single trees sway, and a few silent pigeons in the hub hop and fly off when she comes.
    /// Only renderers with no child, collider or obstacle are moved, and never one that a sticker sits on. Lite and reduce motion: everything stands still, no pigeons.
    /// </summary>
    public sealed class LifeScenery : MonoBehaviour
    {
        enum Kind { Awning, Flag, Tree }

        struct Item { public Renderer R; public Transform T; public Vector3 P, S, Pivot; public Quaternion Q; public Kind Kind; public float Phase; public bool Hold, Moved; }

        sealed class Pigeon
        {
            public Transform T, WingL, WingR; public Renderer Body, L, R;
            public Vector3 Home, From, To, Velocity; public float Ground, T0, Next; public int State;   // 0 ground, 1 hop, 2 flying off, 3 away, 4 coming back
        }

        readonly List<Item> _items = new List<Item>();
        readonly List<Pigeon> _birds = new List<Pigeon>();
        PlayerController _player;
        float _wait = -1f;
        int _interests = -1;
        bool _still;
        Mesh _body, _wing;
        Material _grey;

        public int Moving { get { return _items.Count; } }
        public int Pigeons { get { return _birds.Count; } }

        void OnEnable() { SceneManager.sceneLoaded += Loaded; _wait = 3f; }
        void OnDisable() { SceneManager.sceneLoaded -= Loaded; }

        void Loaded(Scene s, LoadSceneMode m) { _wait = 3f; }

        /// <summary>The scene objects this may move, by name.</summary>
        public static int KindOf(string name)
        {
            if (name.StartsWith("Fade12_Tree_", System.StringComparison.Ordinal)) return (int)Kind.Tree;
            if (name.IndexOf("_awn_", System.StringComparison.Ordinal) >= 0) return (int)Kind.Awning;
            if (name.StartsWith("Pennants", System.StringComparison.Ordinal)) return (int)Kind.Flag;
            if (name.StartsWith("Bunting", System.StringComparison.Ordinal) && name.Length > 7 && char.IsDigit(name[7])) return (int)Kind.Flag;   // the flags, not their cord
            return -1;
        }

        void Collect()
        {
            Settle();
            _items.Clear();
            foreach (Pigeon b in _birds) if (b.T != null) Destroy(b.T.gameObject);
            _birds.Clear();
            _player = FindFirstObjectByType<PlayerController>();
            Material trim = null;
            foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))   // once a place
            {
                if (trim == null && r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("t12_trim_white", System.StringComparison.Ordinal)) trim = r.sharedMaterial;
                int k = KindOf(r.gameObject.name);
                if (k < 0 || !LifeSwitch.Scenery || r.isPartOfStaticBatch) continue;
                Transform t = r.transform;
                if (t.childCount > 0 || Vector3.Dot(t.up, Vector3.up) < 0.999f || t.GetComponent<Collider>() != null || t.GetComponent<Obstacle>() != null) continue;
                Bounds b = r.bounds;
                var it = new Item { R = r, T = t, P = t.position, S = t.localScale, Q = t.rotation, Kind = (Kind)k, Phase = _items.Count * 1.7f };
                it.Pivot = new Vector3(b.center.x, it.Kind == Kind.Tree ? b.min.y : b.max.y, b.center.z);
                _items.Add(it);
            }
            _interests = -1;
            if (trim != null) Grey(trim);
            MakePigeons();
            Debug.Log("WT_LIFE scenery=" + _items.Count + " pigeons=" + _birds.Count);
        }

        /// <summary>A thing a sticker sits on stands still.</summary>
        void Holds()
        {
            if (_interests == LifeRoster.InterestVersion) return;
            _interests = LifeRoster.InterestVersion;
            for (int i = 0; i < _items.Count; i++)
            {
                Item it = _items[i];
                if (it.R == null) continue;
                Bounds b = it.R.bounds; b.Expand(0.5f);
                bool hold = false;
                for (int s = 0; s < LifeRoster.Interests.Count && !hold; s++) hold = LifeRoster.Interests[s] != null && b.Contains(LifeRoster.Interests[s].position);
                if (hold && it.Moved) { Put(it); it.Moved = false; }
                it.Hold = hold;
                _items[i] = it;
            }
        }

        static void Put(Item it) { if (it.T == null) return; it.T.position = it.P; it.T.rotation = it.Q; it.T.localScale = it.S; }

        void Settle()
        {
            for (int i = 0; i < _items.Count; i++) { Item it = _items[i]; if (!it.Moved) continue; Put(it); it.Moved = false; _items[i] = it; }
        }

        void Update()
        {
            if (_wait >= 0f) { _wait -= Time.unscaledDeltaTime; if (_wait < 0f) Collect(); return; }
            bool still = LiteLevel.On || !LifeSwitch.On || LifeSwitch.Reduced;
            if (still != _still)
            {
                _still = still;
                if (still) Settle();
                for (int i = 0; i < _birds.Count; i++) if (_birds[i].T != null) _birds[i].T.gameObject.SetActive(!still);
            }
            if (still) return;
            Holds();
            float time = Time.time;
            float gust = 0.7f + 0.3f * Mathf.Sin(time * 0.31f);
            for (int i = 0; i < _items.Count; i++)
            {
                Item it = _items[i];
                if (it.Hold || it.R == null || !it.R.isVisible) continue;
                float a = time + it.Phase;
                if (it.Kind == Kind.Awning)
                {
                    float s = 1f + 0.022f * gust * Mathf.Sin(a * 2.3f);   // about the top edge, where it is fixed
                    it.T.localScale = new Vector3(it.S.x, it.S.y * s, it.S.z);
                    it.T.position = new Vector3(it.P.x, it.Pivot.y + (it.P.y - it.Pivot.y) * s, it.P.z);
                }
                else if (it.Kind == Kind.Flag)
                    it.T.position = it.P + new Vector3(Mathf.Sin(a * 3.1f) * 0.018f, Mathf.Sin(a * 4.7f) * 0.007f, Mathf.Sin(a * 2.6f) * 0.018f) * gust;
                else
                {
                    Quaternion q = Quaternion.Euler(gust * (0.45f * Mathf.Sin(a * 1.15f) + 0.15f * Mathf.Sin(a * 2.9f)), 0f, gust * 0.7f * Mathf.Sin(a * 0.9f));
                    it.T.rotation = q * it.Q;
                    it.T.position = it.Pivot + q * (it.P - it.Pivot);
                }
                if (!it.Moved) { it.Moved = true; _items[i] = it; }
            }
            Fly(time, Time.deltaTime);
        }

        // ---------------------------------------------------------------- pigeons (silent)

        void Grey(Material from)
        {
            if (_grey != null) return;
            _grey = new Material(from) { name = "Life1_pigeon" };
            var c = new Color(0.42f, 0.45f, 0.55f);
            _grey.SetColor("_BaseColor", c); _grey.SetColor("_Color", c);
        }

        static bool Clear(Vector3 p, Vector3 her, float from)
        {
            if (Obstacle.IsBlocked(p, 0.45f)) return false;
            if ((new Vector2(p.x - her.x, p.z - her.z)).magnitude < from) return false;
            for (int i = 0; i < LifeRoster.Interests.Count; i++) if (LifeRoster.Interests[i] != null && Vector3.Distance(LifeRoster.Interests[i].position, p) < 1.6f) return false;
            return true;
        }

        void MakePigeons()
        {
            if (!LifeSwitch.Pigeons || LifeSwitch.Reduced || LiteLevel.On || _grey == null || _player == null) return;
            var walk = FindFirstObjectByType<Hub12Walk>();
            if (walk == null) return;   // the hub only
            if (_body == null) { _body = BodyMesh(); _wing = WingMesh(); }
            Vector3 her = _player.transform.position;
            foreach (Vector3 flock in new[] { her, new Vector3(-22f, 0f, -6f) })
            {
                int made = 0;
                for (int k = 0; k < 24 && made < 3; k++)
                {
                    float ang = k * 2.39996f, rad = 4.5f + (k % 4) * 0.8f;
                    Vector3 p = flock + new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                    p.y = walk.Ground(p);
                    if (p.y > 0.4f || !Clear(p, her, 3.5f)) continue;
                    _birds.Add(MakePigeon(p, made + _birds.Count));
                    made++;
                }
            }
        }

        Renderer Part(Transform parent, string n, Mesh m)
        {
            var g = new GameObject(n); g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = _grey;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.BlendProbes;
            return r;
        }

        Pigeon MakePigeon(Vector3 at, int n)
        {
            var root = new GameObject("Pigeon" + n).transform;
            root.position = at; root.rotation = Quaternion.Euler(0f, n * 67f, 0f);
            var b = new Pigeon { T = root, Home = at, Ground = at.y, Next = Time.time + Random.Range(0.3f, 2f) };
            b.Body = Part(root, "Body", _body);
            b.L = Part(root, "WingL", _wing); b.R = Part(root, "WingR", _wing);
            b.WingL = b.L.transform; b.WingR = b.R.transform;
            b.WingL.localPosition = new Vector3(-0.06f, 0.14f, 0f); b.WingR.localPosition = new Vector3(0.06f, 0.14f, 0f);
            b.WingL.localScale = new Vector3(-1f, 1f, 1f);
            b.L.enabled = b.R.enabled = false;
            return b;
        }

        static void Ball(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 c, Vector3 r)
        {
            const int Rows = 5, Cols = 8;
            int start = v.Count;
            for (int i = 0; i <= Rows; i++)
            {
                float a = Mathf.PI * i / Rows - Mathf.PI * 0.5f;
                for (int j = 0; j <= Cols; j++)
                {
                    float o = 2f * Mathf.PI * j / Cols;
                    var u = new Vector3(Mathf.Cos(a) * Mathf.Cos(o), Mathf.Sin(a), Mathf.Cos(a) * Mathf.Sin(o));
                    v.Add(c + Vector3.Scale(u, r)); n.Add(u);
                }
            }
            for (int i = 0; i < Rows; i++)
                for (int j = 0; j < Cols; j++)
                {
                    int a0 = start + i * (Cols + 1) + j, a1 = a0 + Cols + 1;
                    t.Add(a0); t.Add(a1); t.Add(a0 + 1); t.Add(a0 + 1); t.Add(a1); t.Add(a1 + 1);
                }
        }

        static Mesh Done(string name, List<Vector3> v, List<Vector3> n, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, new Vector2[v.Count]); m.SetTriangles(t, 0);
            m.RecalculateTangents(); m.RecalculateBounds(); m.UploadMeshData(true);
            return m;
        }

        static Mesh BodyMesh()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            Ball(v, n, t, new Vector3(0f, 0.11f, 0f), new Vector3(0.085f, 0.085f, 0.14f));
            Ball(v, n, t, new Vector3(0f, 0.22f, 0.11f), new Vector3(0.052f, 0.055f, 0.058f));
            Ball(v, n, t, new Vector3(0f, 0.215f, 0.175f), new Vector3(0.012f, 0.01f, 0.03f));   // beak
            Ball(v, n, t, new Vector3(0f, 0.12f, -0.17f), new Vector3(0.05f, 0.012f, 0.09f));    // tail
            Ball(v, n, t, new Vector3(-0.03f, 0.025f, 0f), new Vector3(0.008f, 0.035f, 0.008f));
            Ball(v, n, t, new Vector3(0.03f, 0.025f, 0f), new Vector3(0.008f, 0.035f, 0.008f));
            return Done("Life1_pigeon_body", v, n, t);
        }

        static Mesh WingMesh()
        {
            var v = new List<Vector3> { new Vector3(0f, 0f, 0.09f), new Vector3(0f, 0f, -0.08f), new Vector3(0.24f, 0f, -0.05f), new Vector3(0f, 0f, 0.09f), new Vector3(0f, 0f, -0.08f), new Vector3(0.24f, 0f, -0.05f) };
            var n = new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.down, Vector3.down, Vector3.down };
            var t = new List<int> { 0, 2, 1, 3, 4, 5 };
            return Done("Life1_pigeon_wing", v, n, t);
        }

        void Fly(float time, float dt)
        {
            if (_player == null || dt <= 0f) return;
            Vector3 her = _player.transform.position;
            for (int i = 0; i < _birds.Count; i++)
            {
                Pigeon b = _birds[i];
                if (b.T == null) continue;
                Vector3 p = b.T.position;
                float dx = p.x - her.x, dz = p.z - her.z, near = dx * dx + dz * dz;
                if (b.State <= 1 && near < 2.4f * 2.4f)
                {
                    var away = new Vector3(dx, 0f, dz).normalized;
                    b.Velocity = away * 3.2f + Vector3.up * 2.4f;
                    b.State = 2; b.T0 = time; b.L.enabled = b.R.enabled = true;
                    b.T.rotation = Quaternion.LookRotation(away, Vector3.up);
                }
                switch (b.State)
                {
                    case 0:
                        if (time < b.Next) { float peck = Mathf.Max(0f, Mathf.Sin(time * 7f + i * 2f)) * Mathf.Max(0f, Mathf.Sin(time * 0.8f + i)); b.Body.transform.localRotation = Quaternion.Euler(peck * 24f, 0f, 0f); break; }
                        float ang = Random.Range(0f, 6.283f);
                        Vector3 to = p + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 0.28f;
                        if ((to - b.Home).sqrMagnitude > 1f) to = Vector3.MoveTowards(p, b.Home, 0.28f);
                        if (Obstacle.IsBlocked(to, 0.3f)) { b.Next = time + 1f; break; }
                        b.From = p; b.To = to; b.T0 = time; b.State = 1;
                        b.Body.transform.localRotation = Quaternion.identity;
                        Vector3 face = to - p; face.y = 0f; if (face.sqrMagnitude > 1e-4f) b.T.rotation = Quaternion.LookRotation(face.normalized, Vector3.up);
                        break;
                    case 1:
                        float u = Mathf.Clamp01((time - b.T0) / 0.22f);
                        b.T.position = Vector3.Lerp(b.From, b.To, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 0.09f);
                        if (u >= 1f) { b.State = 0; b.Next = time + Random.Range(0.5f, 2.8f); }
                        break;
                    case 2:
                        b.Velocity += Vector3.up * (1.6f * dt);
                        b.T.position = p + b.Velocity * dt;
                        Flap(b, time);
                        if (time - b.T0 > 2.2f) { b.State = 3; b.T0 = time; b.Body.enabled = b.L.enabled = b.R.enabled = false; }
                        break;
                    case 3:
                        float hx = b.Home.x - her.x, hz = b.Home.z - her.z;
                        if (time - b.T0 < 8f || hx * hx + hz * hz < 36f) break;
                        b.State = 4; b.T0 = time; b.From = b.Home + new Vector3(1.6f, 2.6f, 1.2f);
                        b.T.position = b.From; b.Body.enabled = b.L.enabled = b.R.enabled = true;
                        Vector3 back = b.Home - b.From; back.y = 0f; b.T.rotation = Quaternion.LookRotation(back.normalized, Vector3.up);
                        break;
                    case 4:
                        float k = Mathf.Clamp01((time - b.T0) / 1.2f), s = k * k * (3f - 2f * k);
                        b.T.position = Vector3.Lerp(b.From, b.Home, s);
                        Flap(b, time);
                        if (k >= 1f) { b.State = 0; b.Next = time + 1f; b.L.enabled = b.R.enabled = false; }
                        break;
                }
            }
        }

        static void Flap(Pigeon b, float time)
        {
            float f = Mathf.Sin(time * 26f) * 55f;
            b.WingL.localRotation = Quaternion.Euler(0f, 0f, -f); b.WingR.localRotation = Quaternion.Euler(0f, 0f, f);
            b.Body.transform.localRotation = Quaternion.identity;
        }

        void OnDestroy()
        {
            foreach (Pigeon b in _birds) if (b.T != null) Destroy(b.T.gameObject);
            if (_body != null) Destroy(_body);
            if (_wing != null) Destroy(_wing);
            if (_grey != null) Destroy(_grey);
        }
    }
}
