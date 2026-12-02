using System;
using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// Phase 12.2 (HUB12): where she can walk in the new neighborhood (scene Hub12, the town in the new look), as a raster instead of circles and boxes.
    /// Hub12Wiring (Editor) measures the town's own geometry into a grid of <see cref="cell"/> metres: for each cell the distance to the nearest thing at
    /// body height (walls, doors, railings, hedges, stalls, benches, lamp posts, tree trunks, the pond water, people standing still, and every bit of ground
    /// that cannot be reached from the bus stop), and the height of the ground there (the sidewalks are 0.15 m above the road). <see cref="data"/> holds
    /// both: width x height bytes of distance in centimetres (capped at 2.55 m), then width x height bytes of ground height ((y + 0.5) x 100).
    /// While this scene is open the grid is <see cref="Obstacle"/>'s walk mask, so IsBlocked and PushOut (and the path grid through them) use it.
    /// It also keeps the walkers on the ground: the Player, Bellatrix and the townspeople walk on the flat y = 0 plane, and their roots in
    /// <see cref="grounded"/> are lifted to the ground height after they move (onto the sidewalk's 0.15 m).
    /// 12.2 (HUB12b): Bellatrix follows her through gates. DogFollower runs straight at the Star and slides along whatever is in the way, so a fence between them
    /// (the dog run's, the park railings) would stop the dog outside. Here her walk leaves a trail (a point every 0.4 m); while the straight line from the dog to
    /// her crosses something blocked, the dog is led to the newest trail point he can see (a lead point, with a short follow distance), so he goes the way she went,
    /// through the gate; as soon as he can see her again he follows her as before. Logs WT_HUB12_DOG lead=on|off.
    /// </summary>
    public sealed class Hub12Walk : MonoBehaviour
    {
        public TextAsset data;
        public float x0, z0, cell = 0.25f;
        public int width, height;
        public Transform[] grounded = new Transform[0];
        [Tooltip("12.2 (HUB12b): the Star and Bellatrix, for the dog's way through gates.")]
        public Transform player;
        public DogFollower dog;
        [Tooltip("12.2 (FIX12): a soft ring under her feet, so she is easy to find among the townspeople: drawn with this material (the contact shadow's) and a ring made at run time. Null = no ring.")]
        public Material ringMaterial;
        public float ringSize = 0.95f;
        [Tooltip("12.2 (FIX12): the size of the pins (name tags) on this hub, as a share of the usual size.")]
        public float pinScale = 1f;

        /// <summary>12.2 (FIX12): the pin size WorldUi uses now: this hub's <see cref="pinScale"/> while it is open, else 1.</summary>
        public static float ActivePinScale { get { return s_Active != null ? s_Active.pinScale : 1f; } }
        static Hub12Walk s_Active;
        /// <summary>12.2 (FIX12): true while the new neighborhood's walk grid is in use (scene Hub12).</summary>
        public static bool IsOpen { get { return s_Active != null; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Active = null; }

        Transform _ring;
        Material _ringMat;
        Texture2D _ringTex;

        byte[] _b;
        float[] _y;
        Func<Vector3, float, bool> _blocked;
        Func<Vector3, float, Vector3> _push;

        public bool Loaded { get { return _b != null; } }

        // the dog's way through gates
        const int TrailMax = 48;
        const float TrailStep = 0.4f;
        readonly Vector3[] _trail = new Vector3[TrailMax];
        int _trailN, _trailHead;
        Vector3 _lastP;
        bool _trailOn;
        Transform _lead;
        float _dogFollow = -1f, _nextDog;
        bool _leading;
        float _nextDogLog;
        static bool s_Test;
        /// <summary>True while Bellatrix is led along the Star's trail (the straight way to her is blocked).</summary>
        public bool DogLed { get { return _leading; } }

        void OnEnable()
        {
            _b = data != null ? data.bytes : null;
            if (_b == null || width <= 0 || height <= 0 || _b.Length < width * height * 2)
            {
                Debug.LogWarning("[hub12] walk mask missing or short: " + (_b != null ? _b.Length : -1) + " bytes for " + width + "x" + height);
                _b = null;
                return;
            }
            s_Test = Application.absoluteURL != null && Application.absoluteURL.Contains("wt_test");
            _blocked = Blocked;
            _push = PushOut;
            Obstacle.MaskBlocked = _blocked;
            Obstacle.MaskPushOut = _push;
            _y = new float[grounded.Length];
            for (int i = 0; i < grounded.Length; i++) if (grounded[i] != null) _y[i] = Ground(grounded[i].position);
            s_Active = this;
            MakeRing();
            Debug.Log("WT_HUB12_WALK grid=" + width + "x" + height + " cell=" + cell + " grounded=" + grounded.Length + " ring=" + (_ring != null ? 1 : 0) + " pins=" + pinScale.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
        }

        void OnDisable()
        {
            if (s_Active == this) s_Active = null;
            if (_ring != null) _ring.gameObject.SetActive(false);
            ReleaseDog();
            if (_blocked != null && Obstacle.MaskBlocked == _blocked) Obstacle.MaskBlocked = null;
            if (_push != null && Obstacle.MaskPushOut == _push) Obstacle.MaskPushOut = null;
        }

        // ---------- the grid ----------

        float Dist(int i, int j)
        {
            if (i < 0 || j < 0 || i >= width || j >= height) return 0f;
            return _b[i + j * width] * 0.01f;
        }

        float Height(int i, int j)
        {
            i = Mathf.Clamp(i, 0, width - 1); j = Mathf.Clamp(j, 0, height - 1);
            return _b[width * height + i + j * width] * 0.01f - 0.5f;
        }

        /// <summary>Metres from a ground point to the nearest thing she cannot walk through (0 inside one, and outside the grid).</summary>
        public float Distance(Vector3 p)
        {
            if (_b == null) return 99f;
            float fx = (p.x - x0) / cell - 0.5f, fz = (p.z - z0) / cell - 0.5f;
            int i = Mathf.FloorToInt(fx), j = Mathf.FloorToInt(fz);
            float tx = fx - i, tz = fz - j;
            float a = Mathf.Lerp(Dist(i, j), Dist(i + 1, j), tx), b = Mathf.Lerp(Dist(i, j + 1), Dist(i + 1, j + 1), tx);
            return Mathf.Lerp(a, b, tz);
        }

        /// <summary>The ground height at a point (the sidewalks 0.15 m, the road and the plaza 0).</summary>
        public float Ground(Vector3 p)
        {
            if (_b == null) return 0f;
            float fx = (p.x - x0) / cell - 0.5f, fz = (p.z - z0) / cell - 0.5f;
            int i = Mathf.FloorToInt(fx), j = Mathf.FloorToInt(fz);
            float tx = fx - i, tz = fz - j;
            float a = Mathf.Lerp(Height(i, j), Height(i + 1, j), tx), b = Mathf.Lerp(Height(i, j + 1), Height(i + 1, j + 1), tx);
            return Mathf.Lerp(a, b, tz);
        }

        public bool Blocked(Vector3 p, float margin) { return Distance(p) < margin; }

        /// <summary>
        /// 12.3 (HILL12): the wardrobe close-up's camera stands <paramref name="dist"/> m from her along <paramref name="dir"/> at 1.5 m; a flower planter or a hedge
        /// between the lens and her (and Bellatrix beside her) cut off her lower legs. This turns the direction by up to 80 degrees, the smallest turn first, to the
        /// first one whose strip of ground (her own and the dog's, 0.9 m wide) is clear on the walk mask and whose lens spot is not in a wall; the given direction
        /// when none is (or outside the neighborhood).
        /// </summary>
        public static Vector3 ClearCloseDir(Vector3 star, Vector3 dir, float dist)
        {
            if (s_Active == null || s_Active._b == null) return dir;
            float[] turns = { 0f, 20f, -20f, 40f, -40f, 60f, -60f, 80f, -80f };
            foreach (float a in turns)
            {
                Vector3 d = Quaternion.Euler(0f, a, 0f) * dir; d.y = 0f; d.Normalize();
                if (s_Active.StripClear(star, d, dist)) return d;
            }
            return dir;
        }

        bool StripClear(Vector3 star, Vector3 d, float dist)
        {
            Vector3 right = Vector3.Cross(Vector3.up, d);
            if (Distance(star + d * dist) < 0.6f) return false;   // the lens must not sit in a wall or a tree
            for (float t = 0.9f; t < dist - 0.4f; t += 0.25f)
                foreach (float side in new[] { 0f, 0.45f, -0.45f, 1.15f })   // her line, a hand to each side, and Bellatrix's (on the viewer's right)
                {
                    Vector3 p = star + d * t + right * side;
                    if (Distance(p) < 0.12f) return false;
                }
            return true;
        }

        /// <summary>Moves a ground point out along the distance field until it is margin metres clear (deep inside a blocked area: to the nearest clear cell).</summary>
        public Vector3 PushOut(Vector3 p, float margin)
        {
            for (int k = 0; k < 5; k++)
            {
                float d = Distance(p);
                if (d >= margin) return p;
                float h = cell * 0.5f;
                Vector2 g = new Vector2(Distance(p + new Vector3(h, 0, 0)) - Distance(p - new Vector3(h, 0, 0)), Distance(p + new Vector3(0, 0, h)) - Distance(p - new Vector3(0, 0, h)));
                if (g.sqrMagnitude < 1e-6f) return Nearest(p, margin);
                g.Normalize();
                float step = margin - d + 0.02f;
                p.x += g.x * step; p.z += g.y * step;
            }
            return Distance(p) >= margin ? p : Nearest(p, margin);
        }

        Vector3 Nearest(Vector3 p, float margin)
        {
            int ci = Mathf.FloorToInt((p.x - x0) / cell), cj = Mathf.FloorToInt((p.z - z0) / cell);
            int best = -1; float bestD = float.MaxValue;
            int r = Mathf.CeilToInt(3f / cell);
            for (int j = cj - r; j <= cj + r; j++)
                for (int i = ci - r; i <= ci + r; i++)
                {
                    if (Dist(i, j) < margin + 0.05f) continue;
                    float dx = i - ci, dz = j - cj, d = dx * dx + dz * dz;
                    if (d < bestD) { bestD = d; best = i + j * width; }
                }
            if (best < 0) return p;
            return new Vector3(x0 + (best % width + 0.5f) * cell, p.y, z0 + (best / width + 0.5f) * cell);
        }

        // ---------- Bellatrix through gates ----------

        void Update()
        {
            if (_b == null || dog == null || player == null) return;
            Vector3 p = player.position; p.y = 0f;
            if (!_trailOn || (p - _lastP).sqrMagnitude > 16f) { _trailN = 0; _trailOn = true; _lastP = p; Trail(p); }   // a jump (a door, a reset): a new trail
            else if ((p - _lastP).sqrMagnitude > TrailStep * TrailStep) { _lastP = p; Trail(p); }
            if (Time.unscaledTime < _nextDog) return;
            _nextDog = Time.unscaledTime + 0.1f;
            if (s_Test && Time.unscaledTime >= _nextDogLog)
            {
                // test only (?wt_test): where she and Bellatrix are, once a second
                _nextDogLog = Time.unscaledTime + 1f;
                Vector3 dp = dog.transform.position;
                Debug.Log("WT_HUB12_DOGPOS star=" + p.x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ":" + p.z.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                    + " dog=" + dp.x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ":" + dp.z.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " led=" + (_leading ? 1 : 0));
            }
            if (!dog.enabled) return;
            if (dog.target != player && !(_leading && dog.target == _lead))
            {
                // someone else has him (a pose, a shot): hands off, and his own follow distance back
                if (_leading) { _leading = false; if (_dogFollow > 0f) dog.followDistance = _dogFollow; }
                return;
            }
            Vector3 d = dog.transform.position; d.y = 0f;
            if (Clear(d, p)) { ReleaseDog(); return; }
            for (int k = 0; k < _trailN; k++)
            {
                Vector3 q = _trail[(_trailHead - 1 - k + TrailMax) % TrailMax];   // newest first
                if ((q - d).sqrMagnitude < 0.04f || !Clear(d, q)) continue;
                LeadDog(q);
                return;
            }
            ReleaseDog();
        }

        void Trail(Vector3 p)
        {
            _trail[_trailHead] = p;
            _trailHead = (_trailHead + 1) % TrailMax;
            if (_trailN < TrailMax) _trailN++;
        }

        /// <summary>Whether the straight way from a to b keeps clear of everything blocked (sampled every 0.2 m).</summary>
        bool Clear(Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a; ab.y = 0f;
            float len = ab.magnitude;
            int n = Mathf.CeilToInt(len / 0.2f);
            for (int i = 1; i < n; i++) if (Distance(a + ab * (i / (float)n)) < 0.18f) return false;
            return true;
        }

        void LeadDog(Vector3 q)
        {
            if (_lead == null) { _lead = new GameObject("Hub12DogLead").transform; _lead.SetParent(transform, false); }
            _lead.position = q;
            if (_leading) return;
            _leading = true;
            _dogFollow = dog.followDistance;
            dog.followDistance = 0.25f;
            dog.target = _lead;
            Debug.Log("WT_HUB12_DOG lead=on at=" + q.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ":" + q.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
        }

        void ReleaseDog()
        {
            if (!_leading) return;
            _leading = false;
            if (dog != null)
            {
                if (_lead != null && dog.target == _lead) dog.target = player;
                if (_dogFollow > 0f) dog.followDistance = _dogFollow;
            }
            Debug.Log("WT_HUB12_DOG lead=off");
        }

        // ---------- the ring under her (12.2 FIX12) ----------

        /// <summary>A flat quad under her feet with a soft gold ring and a faint shadow inside it (the texture is drawn here, no image file).</summary>
        void MakeRing()
        {
            if (_ring != null) { _ring.gameObject.SetActive(true); return; }
            if (ringMaterial == null || player == null) return;
            const int N = 128;
            _ringTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "hub12_ring", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    float x = (i + 0.5f) / N * 2f - 1f, y = (j + 0.5f) / N * 2f - 1f, r = Mathf.Sqrt(x * x + y * y);
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.8f) / 0.11f);   // the band at 0.8 of the radius, soft both sides
                    ring = ring * ring * (3f - 2f * ring);
                    float shade = r < 0.8f ? 0.22f * (1f - Mathf.SmoothStep(0.5f, 0.8f, r)) : 0f;   // a faint contact shadow inside
                    float a = Mathf.Max(ring * 0.85f, shade);
                    Color c = Color.Lerp(new Color(0.12f, 0.1f, 0.2f), new Color(1f, 0.86f, 0.42f), ring >= shade ? 1f : 0f);
                    px[i + j * N] = new Color(c.r, c.g, c.b, a);
                }
            _ringTex.SetPixels32(px);
            _ringTex.Apply(false, true);
            _ringMat = new Material(ringMaterial) { name = "hub12_ring" };
            _ringMat.SetTexture("_BaseMap", _ringTex);
            _ringMat.SetColor("_BaseColor", Color.white);
            if (_ringMat.HasProperty("_Color")) _ringMat.SetColor("_Color", Color.white);
            var mesh = new Mesh { name = "hub12_ring_quad" };
            mesh.vertices = new[] { new Vector3(-.5f, 0f, -.5f), new Vector3(-.5f, 0f, .5f), new Vector3(.5f, 0f, .5f), new Vector3(.5f, 0f, -.5f) };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject("Hub12Ring");
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(ringSize, 1f, ringSize);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _ringMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            _ring = go.transform;
            PlaceRing();
        }

        void PlaceRing()
        {
            if (_ring == null || player == null) return;
            bool on = player.gameObject.activeInHierarchy;
            if (_ring.gameObject.activeSelf != on) _ring.gameObject.SetActive(on);
            Vector3 p = player.position;
            _ring.position = new Vector3(p.x, p.y + 0.03f, p.z);
        }

        void OnDestroy()
        {
            if (_ringMat != null) Destroy(_ringMat);
            if (_ringTex != null) Destroy(_ringTex);
        }

        // ---------- on the ground ----------

        void LateUpdate()
        {
            if (_b == null) return;
            float k = 1f - Mathf.Exp(-20f * Time.deltaTime);
            for (int i = 0; i < grounded.Length; i++)
            {
                Transform t = grounded[i];
                if (t == null) continue;
                Vector3 p = t.position;
                _y[i] = Mathf.Lerp(_y[i], Ground(p), k);
                p.y = _y[i];
                t.position = p;
            }
            PlaceRing();
        }
    }
}
