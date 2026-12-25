using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World
{
    /// <summary>
    /// ART-K: the hub's shop windows showed a flat cream back wall. Just in front of it each of the seven shops now gets a warm gradient and dark shapes of what it sells,
    /// made at run time from vertex colours: one mesh a shop, one shared material (the particle shader, set opaque), no textures, no lights. Off: <see cref="On"/> = false.
    /// The shop numbers are Town12Builder's (MakeRow and Shell); a shop whose glass is not where they say is left alone.
    /// </summary>
    public static class ShopDressing
    {
        public static bool On = true;
        public const float RowZ = 21.5f, Kerb = 0.15f, BackZ = 2.31f, ShapeZ = 2.24f;

        public enum Kind { Dresses, Lamps, Records, Bread, Pets, Flasks, Books }
        public struct Shop { public string name; public float x, w, gf, door; public Kind kind; public Shop(string n, float x, float w, float gf, float door, Kind k) { name = n; this.x = x; this.w = w; this.gf = gf; this.door = door; kind = k; } }
        public static readonly Shop[] Shops =
        {
            new Shop("Boutique", -33.5f, 9f, 4.2f, 2.6f, Kind.Dresses), new Shop("Furniture", -24f, 10f, 4.2f, -3.2f, Kind.Lamps), new Shop("Music", -14.75f, 8.5f, 4f, 0f, Kind.Records),
            new Shop("Bakery", -6f, 9f, 4f, 2.8f, Kind.Bread), new Shop("PetShop", 2.75f, 8.5f, 4f, -2.4f, Kind.Pets), new Shop("ScienceLab", 12f, 10f, 4.2f, 3f, Kind.Flasks),
            new Shop("Writing", 36.5f, 11f, 4.2f, -3.4f, Kind.Books),
        };

        static Color C(int rgb) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f); }

        /// <summary>Triangles in drawing order (the material does not write depth): back first.</summary>
        public sealed class Shapes
        {
            public readonly List<Vector3> V = new List<Vector3>(); public readonly List<Color> Col = new List<Color>(); public readonly List<int> T = new List<int>();
            public void Add(Shapes o) { int i = V.Count; V.AddRange(o.V); Col.AddRange(o.Col); foreach (int t in o.T) T.Add(t + i); }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
            {
                int i = V.Count;
                V.Add(a); V.Add(b); V.Add(c); V.Add(d); Col.Add(ca); Col.Add(cb); Col.Add(cc); Col.Add(cd);
                T.Add(i); T.Add(i + 1); T.Add(i + 2); T.Add(i); T.Add(i + 2); T.Add(i + 3);
            }
            /// <summary>A flat shape: width at the bottom and at the top.</summary>
            public void Trap(float x, float y, float z, float bottom, float top, float h, Color c)
            {
                Quad(new Vector3(x - bottom / 2, y, z), new Vector3(x - top / 2, y + h, z), new Vector3(x + top / 2, y + h, z), new Vector3(x + bottom / 2, y, z), c, c, c, c);
            }
            public void Box(float x, float y, float z, float w, float h, Color c) { Trap(x, y, z, w, w, h, c); }
            public void Disc(float x, float y, float z, float r, Color c)
            {
                int i = V.Count;
                V.Add(new Vector3(x, y, z)); Col.Add(c);
                for (int k = 0; k <= 10; k++) { float a = -k * Mathf.PI / 5f; V.Add(new Vector3(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, z)); Col.Add(c); }
                for (int k = 1; k <= 10; k++) { T.Add(i); T.Add(i + k); T.Add(i + k + 1); }
            }
        }

        /// <summary>The window openings of a shop, left and right of its door (x from the shop's middle).</summary>
        public static List<Vector2> Sections(float w, float door)
        {
            var list = new List<Vector2>();
            float left = -w / 2f + 0.6f, right = w / 2f - 0.6f, dl = door - 0.73f, dr = door + 0.73f;
            if (dl - left >= 0.6f) list.Add(new Vector2(left, dl));
            if (right - dr >= 0.6f) list.Add(new Vector2(dr, right));
            return list;
        }

        public static Shapes Make(Shop s)
        {
            var m = new Shapes();
            float y0 = Kerb + 0.06f, y2 = Kerb + s.gf - 0.84f, y1 = Mathf.Lerp(y0, y2, 0.55f), z = RowZ + BackZ, half = (s.w - 1.2f) / 2f;
            Color low = C(0x4a2718), mid = C(0xa8672f), top = C(0xe0ac5c);
            m.Quad(new Vector3(s.x - half, y0, z), new Vector3(s.x - half, y1, z), new Vector3(s.x + half, y1, z), new Vector3(s.x + half, y0, z), low, mid, mid, low);
            m.Quad(new Vector3(s.x - half, y1, z), new Vector3(s.x - half, y2, z), new Vector3(s.x + half, y2, z), new Vector3(s.x + half, y1, z), mid, top, top, mid);
            z = RowZ + ShapeZ;
            Color dark = C(0x35190f), shade = C(0x5a2f1a), glow = C(0xffdc8a);
            Color[] spines = { C(0x7a2f2a), C(0x2f4a5c), C(0x3f5a34), C(0x6a4a22), C(0x4d2f55) };
            int n = 0;
            foreach (Vector2 sec in Sections(s.w, s.door))
            {
                float a = s.x + sec.x + 0.1f, b = s.x + sec.y - 0.1f, width = b - a;
                if (width < 0.8f) continue;   // too narrow for a shelf
                if (s.kind == Kind.Dresses)
                {
                    m.Box((a + b) / 2, Kerb + 2.55f, z, width, 0.05f, dark);
                    for (float x = a + 0.3f; x <= b - 0.25f; x += 0.62f, n++)
                    {
                        Color c = n % 3 == 0 ? dark : spines[n % spines.Length];
                        m.Box(x, Kerb + 2.4f, z, 0.03f, 0.16f, dark);
                        m.Trap(x, Kerb + 2.05f, z, 0.22f, 0.34f, 0.36f, c);
                        m.Trap(x, Kerb + 1.25f + (n % 2) * 0.18f, z, 0.56f, 0.2f, 0.82f - (n % 2) * 0.18f, c);
                    }
                    continue;
                }
                for (int row = 0; row < 3; row++)
                {
                    float y = Kerb + 0.75f + row * 0.72f;
                    if (y + 0.6f > y2) break;
                    m.Box((a + b) / 2, y - 0.07f, z, width, 0.07f, dark);
                    float step = s.kind == Kind.Books ? 0.14f : s.kind == Kind.Lamps ? 0.75f : 0.5f;
                    for (float x = a + step * 0.6f; x <= b - step * 0.5f; x += step, n++)
                    {
                        int pick = (n * 7 + row * 3) % 5;
                        switch (s.kind)
                        {
                            case Kind.Books:
                                if (pick == 4 && n % 3 == 0) break;   // a gap now and then
                                m.Box(x, y, z, 0.12f, 0.3f + pick * 0.055f, spines[(n + row) % spines.Length]); break;
                            case Kind.Lamps:
                                if ((n + row) % 2 == 0) { m.Box(x, y, z, 0.05f, 0.28f, dark); m.Trap(x, y + 0.26f, z, 0.36f, 0.2f, 0.24f, glow); }
                                else { m.Trap(x, y, z, 0.2f, 0.28f, 0.14f, shade); m.Disc(x, y + 0.26f, z, 0.14f, dark); }
                                break;
                            case Kind.Records:
                                if (row == 2) { m.Disc(x, y + 0.14f, z, 0.14f, dark); m.Box(x, y + 0.2f, z, 0.05f, 0.36f, dark); break; }
                                m.Disc(x, y + 0.22f, z, 0.21f, dark); m.Disc(x, y + 0.22f, z, 0.065f, spines[pick]); break;
                            case Kind.Bread:
                                if ((n + row) % 3 == 0) { m.Trap(x, y, z, 0.3f, 0.34f, 0.16f, shade); m.Disc(x, y + 0.22f, z, 0.12f, C(0x8a4a24)); }
                                else { m.Trap(x, y, z, 0.38f, 0.3f, 0.12f, C(0x7a3f1c)); m.Trap(x, y + 0.12f, z, 0.3f, 0.12f, 0.08f, C(0x7a3f1c)); }
                                break;
                            case Kind.Pets:
                                if ((n + row) % 2 == 0) { m.Box(x, y + 0.08f, z, 0.26f, 0.08f, dark); foreach (float d in new[] { -0.14f, 0.14f }) { m.Disc(x + d, y + 0.08f, z, 0.06f, dark); m.Disc(x + d, y + 0.17f, z, 0.06f, dark); } }
                                else { m.Box(x, y, z, 0.28f, 0.36f, spines[pick]); m.Disc(x, y + 0.18f, z, 0.07f, shade); }
                                break;
                            case Kind.Flasks:
                                Color liquid = spines[(pick + 1) % spines.Length];
                                if (pick < 3) m.Trap(x, y, z, 0.32f, 0.08f, 0.28f, liquid); else m.Disc(x, y + 0.15f, z, 0.15f, liquid);
                                m.Box(x, y + 0.26f, z, 0.07f, 0.18f, dark); break;
                        }
                    }
                }
            }
            return m;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { s_Mat = null; SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded; }
        static void OnLoaded(Scene s, LoadSceneMode mode) { if (On && s.name == "Hub12") Apply(s); }

        static Material s_Mat;
        static Material Shared()
        {
            if (s_Mat != null) return s_Mat;
            Material src = Resources.Load<Material>("WorldGfx/gfx_particle_chip");
            if (src == null) return null;
            s_Mat = new Material(src) { name = "artk_window (runtime)", renderQueue = 2999 };   // before the panes in front of it
            s_Mat.SetFloat("_Shape", 2f); s_Mat.SetFloat("_Boost", 1f);
            s_Mat.SetFloat("_SrcBlend", 1f); s_Mat.SetFloat("_DstBlend", 0f);   // One, Zero: opaque
            return s_Mat;
        }

        public static Mesh ToMesh(Shapes s, string name)
        {
            var colors = new Color[s.Col.Count];
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            for (int i = 0; i < colors.Length; i++) colors[i] = linear ? s.Col[i].linear : s.Col[i];
            var uv = new Vector2[colors.Length];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(0.5f, 0.5f);   // the middle of the chip: solid
            var mesh = new Mesh { name = name };
            mesh.SetVertices(s.V); mesh.colors = colors; mesh.uv = uv; mesh.SetTriangles(s.T, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>PERF30: the seven windows as one mesh, so one draw call instead of up to seven. false = one mesh a shop, as before.</summary>
        public static bool Merged = true;

        static void Place(Scene scene, Material mat, Shapes shapes, string name)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            var owned = ToMesh(shapes, name);
            go.AddComponent<MeshFilter>().sharedMesh = owned;
            go.AddComponent<ShopMesh>().mesh = owned;   // goes with the place
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        /// <summary>Returns how many shops were dressed.</summary>
        public static int Apply(Scene scene)
        {
            var glass = new Dictionary<string, Renderer>();
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.name.EndsWith("_glass_shop", System.StringComparison.Ordinal)) glass[r.name] = r;
            Material mat = Shared();
            if (mat == null) return 0;
            int n = 0;
            var all = new Shapes();
            foreach (Shop s in Shops)
            {
                Renderer pane;
                if (!glass.TryGetValue(s.name + "_glass_shop", out pane)) continue;
                Bounds b = pane.bounds;
                if (Mathf.Abs(b.center.x - s.x) > 1.5f || b.min.z > RowZ + 0.6f || b.max.z < RowZ - 0.2f) continue;
                if (Merged) all.Add(Make(s)); else Place(scene, mat, Make(s), "ShopDressing_" + s.name);
                n++;
            }
            if (Merged && n > 0) Place(scene, mat, all, "ShopDressing_all");
            Debug.Log("WT_ARTK_SHOPS " + n);
            return n;
        }
    }

    /// <summary>PREP27: the window mesh is made at run time, so it is destroyed with its object.</summary>
    public sealed class ShopMesh : MonoBehaviour
    {
        public Mesh mesh;
        public void Drop() { if (mesh == null) return; if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); mesh = null; }
        void OnDestroy() { Drop(); }
    }
}
