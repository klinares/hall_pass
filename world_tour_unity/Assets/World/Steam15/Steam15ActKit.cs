using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// STEAM15M3: the small kit the Station Dispatcher and the Airship Run build their props from, on top of the Gear Works' own cube and cylinder meshes (no CreatePrimitive, so no collider class the web build strips; nothing in the scene bundle): parts tinted by a property block on the one plain material,
    /// a sphere, and 7-segment digits (the chart table's axis numbers and the station clock's numerals are meshes, so no font is needed). Meshes are cached and freed by <see cref="Clear"/>.
    /// </summary>
    public sealed class Steam15ActKit
    {
        static readonly Dictionary<string, Mesh> s_Cache = new Dictionary<string, Mesh>();
        public static void Clear() { foreach (Mesh m in s_Cache.Values) if (m != null) { if (Application.isPlaying) Object.Destroy(m); else Object.DestroyImmediate(m); } s_Cache.Clear(); }
        public static int Count { get { return s_Cache.Count; } }

        public static readonly Color Iron = new Color(0.20f, 0.20f, 0.23f), DarkWood = new Color(0.30f, 0.19f, 0.12f), Brass = new Color(0.82f, 0.62f, 0.20f), Copper = new Color(0.72f, 0.42f, 0.22f),
            Steel = new Color(0.56f, 0.58f, 0.62f), Wine = new Color(0.45f, 0.14f, 0.18f), Red = new Color(0.78f, 0.16f, 0.12f), Green = new Color(0.30f, 0.80f, 0.35f), Cream = new Color(0.92f, 0.88f, 0.76f),
            Blue = new Color(0.20f, 0.36f, 0.72f), Gold = new Color(0.98f, 0.78f, 0.18f), White = new Color(0.95f, 0.95f, 0.95f), Smoke = new Color(0.86f, 0.86f, 0.88f), Sky = new Color(0.48f, 0.72f, 0.86f);

        readonly Material _plain; readonly MaterialPropertyBlock _pb = new MaterialPropertyBlock();
        public Steam15ActKit(Material plain) { _plain = plain; }

        /// <summary>A mesh part: filter, renderer with the plain material tinted by a property block, no collider, no shadows (the town's own choice for runtime parts).</summary>
        public Transform Part(Transform parent, string name, Mesh mesh, Vector3 local, Vector3 scale, Color c)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = local; go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); if (_plain != null) r.sharedMaterial = _plain;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            Material skin = Steam15Skin.Pick(c, Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z)));   // ARTC: brass, iron and wood take the pack's material (when it is loaded), the rest keep the flat tint
            if (skin != null) r.sharedMaterial = skin; else Tint(r, c);
            return go.transform;
        }

        public Transform Cube(Transform parent, string name, Vector3 local, Vector3 scale, Color c) { return Part(parent, name, Steam15GearMeshes.Cube(), local, scale, c); }
        public Transform Rod(Transform parent, string name, Vector3 local, Vector3 scale, Color c) { return Part(parent, name, Steam15GearMeshes.Cylinder(), local, scale, c); }

        public void Tint(Renderer r, Color c) { if (r == null) return; if (_plain != null && r.sharedMaterial != _plain) r.sharedMaterial = _plain; _pb.Clear(); _pb.SetColor("_BaseColor", c); _pb.SetColor("_Color", c); r.SetPropertyBlock(_pb); }   // ARTC: a part that changes colour later goes back to the flat material
        public void Tint(Transform t, Color c) { if (t != null) Tint(t.GetComponent<Renderer>(), c); }

        /// <summary>A sphere of diameter 1 (12 by 8), smooth.</summary>
        public static Mesh Sphere()
        {
            Mesh m; if (s_Cache.TryGetValue("sphere", out m) && m != null) return m;
            const int lon = 12, lat = 8; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int j = 0; j <= lat; j++)
                for (int i = 0; i <= lon; i++)
                {
                    float th = j * Mathf.PI / lat, ph = i * Mathf.PI * 2f / lon;
                    var p = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    v.Add(p * 0.5f); n.Add(p);
                }
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    int a = j * (lon + 1) + i, b = a + lon + 1;
                    t.Add(a); t.Add(a + 1); t.Add(b);
                    t.Add(a + 1); t.Add(b + 1); t.Add(b);
                }
            m = new Mesh { name = "Steam15Act_Sphere" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            s_Cache["sphere"] = m; return m;
        }

        // 7-segment layout of a digit in a 0.6 wide, 1.0 tall cell centred on the origin: segments a (top), b (upper right), c (lower right), d (bottom), e (lower left), f (upper left), g (middle)
        static readonly string[] Segs = { "abcdef", "bc", "abged", "abgcd", "fgbc", "afgcd", "afgedc", "abc", "abcdefg", "abcdfg" };

        /// <summary>The bars of a digit (0 to 9) as (centre, size) boxes in a cell 0.6 wide and 1 tall centred on the origin: pure, for the tests.</summary>
        public static List<Rect> DigitBars(int digit)
        {
            var l = new List<Rect>(); const float w = 0.6f, h = 1.0f, th = 0.12f;
            foreach (char s in Segs[Mathf.Clamp(digit, 0, 9)])
            {
                switch (s)
                {
                    case 'a': l.Add(new Rect(0f, h / 2 - th / 2, w - th, th)); break;
                    case 'd': l.Add(new Rect(0f, -h / 2 + th / 2, w - th, th)); break;
                    case 'g': l.Add(new Rect(0f, 0f, w - th, th)); break;
                    case 'b': l.Add(new Rect(w / 2 - th / 2, h / 4, th, h / 2 - th)); break;
                    case 'c': l.Add(new Rect(w / 2 - th / 2, -h / 4, th, h / 2 - th)); break;
                    case 'e': l.Add(new Rect(-w / 2 + th / 2, -h / 4, th, h / 2 - th)); break;
                    case 'f': l.Add(new Rect(-w / 2 + th / 2, h / 4, th, h / 2 - th)); break;
                }
            }
            return l;
        }

        /// <summary>The bars of the number 0 to 99 (one or two digits side by side, centred): pure.</summary>
        public static List<Rect> NumberBars(int n)
        {
            var l = new List<Rect>(); string s = Mathf.Clamp(n, 0, 99).ToString(System.Globalization.CultureInfo.InvariantCulture);
            float step = 0.8f, x0 = -(s.Length - 1) * step * 0.5f;
            for (int i = 0; i < s.Length; i++) foreach (Rect r in DigitBars(s[i] - '0')) l.Add(new Rect(x0 + i * step + r.x, r.y, r.width, r.height));
            return l;
        }

        /// <summary>One mesh (a flat board of thin boxes, 0.02 thick, readable from both sides) for the number n, 1 unit tall; the caller scales it. Cached.</summary>
        public static Mesh Number(int n)
        {
            string key = "num" + n; Mesh m; if (s_Cache.TryGetValue(key, out m) && m != null) return m;
            Mesh cube = Steam15GearMeshes.Cube(); var ci = new List<CombineInstance>();
            foreach (Rect r in NumberBars(n)) ci.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(new Vector3(r.x, r.y, 0f), Quaternion.identity, new Vector3(r.width, r.height, 0.02f)) });
            m = new Mesh { name = "Steam15Act_Num" + n }; m.CombineMeshes(ci.ToArray(), true, true); m.RecalculateBounds();
            s_Cache[key] = m; return m;
        }
    }
}
