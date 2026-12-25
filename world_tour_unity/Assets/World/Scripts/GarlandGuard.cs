using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World
{
    /// <summary>
    /// ART-J: the hub's Christmas garlands hang at about the height of the lens, so fairy bulbs a few centimetres from it showed as huge white hexagons.
    /// While the lens is close to a garland the camera's near plane is pushed out past it (never near her). The garlands are one merged mesh, so they cannot be
    /// faded one by one; their lines are worked out from the lamp posts exactly as Xmas12Builder hung them. Off: <see cref="On"/> = false.
    /// </summary>
    [DefaultExecutionOrder(10000)]   // after FollowCamera has placed the lens
    public sealed class GarlandGuard : MonoBehaviour
    {
        public static bool On = true;
        /// <summary>The guard starts when the lens is this close to a garland's line, metres.</summary>
        public const float Reach = 2.0f;
        public const float MaxNear = 2.2f, KeepFromHead = 1.6f, Past = 0.6f;

        public struct Swag { public Vector3 a, b; public float sag; public Swag(Vector3 a, Vector3 b, float sag) { this.a = a; this.b = b; this.sag = sag; } }

        /// <summary>The garland lines from the lamp posts' bounds centres (the same numbers as Xmas12Builder step 4).</summary>
        public static List<Swag> Swags(IList<Vector3> lamps)
        {
            var north = new List<Vector3>(); var south = new List<Vector3>();
            foreach (Vector3 l in lamps) { if (Mathf.Abs(l.z - 16.9f) < 0.6f) north.Add(l); else if (Mathf.Abs(l.z - 8.4f) < 0.6f) south.Add(l); }
            north.Sort((p, q) => p.x.CompareTo(q.x)); south.Sort((p, q) => p.x.CompareTo(q.x));
            var list = new List<Swag>();
            for (int i = 0; i + 1 < north.Count; i++) if (north[i + 1].x - north[i].x < 13f) list.Add(new Swag(new Vector3(north[i].x, 3.35f, 16.72f), new Vector3(north[i + 1].x, 3.35f, 16.72f), ShopWindowClear.Sag(north[i].x, north[i + 1].x, 0.8f)));
            for (int i = 0; i + 1 < south.Count; i++) if (south[i + 1].x - south[i].x < 9f) list.Add(new Swag(new Vector3(south[i].x, 3.35f, 8.55f), new Vector3(south[i + 1].x, 3.35f, 8.55f), 0.6f));
            foreach (var (xn, xs) in new[] { (-48f, -46f), (-36f, -38f), (-24f, -22f), (-12f, -14f) }) list.Add(new Swag(new Vector3(xn, 3.6f, 16.7f), new Vector3(xs, 3.6f, 8.6f), CrossGarlandLift.Sag(0.9f)));
            return list;
        }

        /// <summary>The wires of small lamps that are there all year, merged into the plaza too (Town12Builder.StringLights: across the street by the plaza, over both cafes).</summary>
        public static List<Swag> Strings()
        {
            var list = new List<Swag>();
            for (float x = -36f; x <= 36f; x += 12f) list.Add(new Swag(new Vector3(x, 3.55f, 16.9f), new Vector3(x + 6f, 3.55f, 8.4f), 0.5f));
            for (float z = -25f; z <= -4f; z += 5.25f)
            {
                list.Add(new Swag(new Vector3(29.4f, 3.5f, z), new Vector3(37.9f, 3.6f, z + 2.6f), 0.5f));
                if (z + 5.25f <= -4f) list.Add(new Swag(new Vector3(29.4f, 3.5f, z), new Vector3(29.4f, 3.5f, z + 5.25f), 0.35f));
            }
            list.Add(new Swag(new Vector3(10f, 3.4f, -18.6f), new Vector3(19.6f, 3.4f, -18.9f), 0.4f));
            list.Add(new Swag(new Vector3(10f, 3.4f, -18.6f), new Vector3(10.1f, 3.4f, -27f), 0.35f));
            return list;
        }

        /// <summary>A wire of lamps runs on from the lens for metres, so the near plane goes further past it than past a garland.</summary>
        public const float StringPast = 1.6f;

        static Vector3 At(Swag s, float u) { Vector3 p = Vector3.Lerp(s.a, s.b, u); p.y -= s.sag * 4f * u * (1f - u); return p; }

        /// <summary>Distance from a point to the nearest garland line (no allocation).</summary>
        public static float Distance(Vector3 p, List<Swag> swags)
        {
            float best = float.MaxValue;
            for (int k = 0; k < swags.Count; k++)
            {
                Swag s = swags[k];
                if (p.x < Mathf.Min(s.a.x, s.b.x) - MaxNear - 1f || p.x > Mathf.Max(s.a.x, s.b.x) + MaxNear + 1f) continue;
                Vector3 prev = s.a;
                for (int i = 1; i <= 16; i++)
                {
                    Vector3 next = At(s, i / 16f), d = next - prev;
                    float t = Mathf.Clamp01(Vector3.Dot(p - prev, d) / Mathf.Max(1e-6f, d.sqrMagnitude));
                    float sq = (prev + d * t - p).sqrMagnitude;
                    if (sq < best) best = sq;
                    prev = next;
                }
            }
            return best == float.MaxValue ? best : Mathf.Sqrt(best);
        }

        /// <summary>The near plane for a lens this far from a garland and this far from her head.</summary>
        public static float Near(float garland, float head, float usual, float past = Past)
        {
            if (garland >= Reach) return usual;
            return Mathf.Max(usual, Mathf.Min(garland + past, Mathf.Min(MaxNear, head - KeepFromHead)));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded; }
        static void OnLoaded(Scene s, LoadSceneMode mode)
        {
            if (!On || s.name != "Hub12") return;
            var go = new GameObject("GarlandGuard");
            SceneManager.MoveGameObjectToScene(go, s);
            go.AddComponent<GarlandGuard>();
        }

        FollowCamera _follow; Camera _cam; float _usual; bool _set;
        GameObject _garlands; List<Swag> _swags; readonly List<Swag> _wires = Strings(); float _nextLook;

        void LateUpdate()
        {
            if ((_garlands == null || !_garlands.activeInHierarchy) && Time.unscaledTime >= _nextLook)
            {
                _nextLook = Time.unscaledTime + 2f;
                _swags = null;
                _garlands = GameObject.Find("StringXmas_Street");   // only in the season's overlay
                if (_garlands != null)
                {
                    var lamps = new List<Vector3>();
                    foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        if (r.name.StartsWith("Fade12_Lamp_", System.StringComparison.Ordinal)) lamps.Add(r.bounds.center);
                    _swags = Swags(lamps);
                }
            }
            if (_follow == null) { _follow = FindFirstObjectByType<FollowCamera>(); if (_follow == null) return; }
            if (_cam == null) _cam = _follow.GetComponent<Camera>();
            if (_cam == null) return;
            if (!On || _follow.frozen || _follow.target == null) { Restore(); return; }
            Vector3 lens = _cam.transform.position, head = _follow.target.position + Vector3.up * 1.5f;
            float usual = _set ? _usual : _cam.nearClipPlane, far = Vector3.Distance(lens, head);
            float near = Near(Distance(lens, _wires), far, usual, StringPast);
            if (_swags != null && _garlands != null && _garlands.activeInHierarchy) near = Mathf.Max(near, Near(Distance(lens, _swags), far, usual));
            if (near > usual) { _usual = usual; _set = true; _cam.nearClipPlane = near; }
            else Restore();
        }

        void Restore() { if (_set && _cam != null) _cam.nearClipPlane = _usual; _set = false; }
        void OnDisable() { Restore(); }
    }
}
