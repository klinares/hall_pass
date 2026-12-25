using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Bake22
{
    /// <summary>
    /// BAKE22: the IBakeMeshes of the contract. Every mesh is built by <see cref="BakeFoodShapes"/> and drawn with WorldTour/Char12 (the game's vertex-colour lit
    /// shader; no new shader, no MaterialPropertyBlock). Pastry bodies are shared and counted: the last piece to go frees the mesh. Dough, tool and topping meshes are
    /// shared and live until <see cref="FreeKept"/> (the room calls it when it unloads). Same arguments, same mesh.
    /// </summary>
    public sealed class BakeFoodMeshes : IBakeMeshes
    {
        sealed class Entry { public Mesh Mesh; public BakeFoodData Data; public int Uses; public bool Keep; }
        static readonly Dictionary<string, Entry> s_Cache = new Dictionary<string, Entry>();
        static Material s_Food;
        static bool s_OwnFood;

        /// <summary>The food material. The room hands over the one in its scene; elsewhere (the street window) one is made from the shader the characters use.</summary>
        public static Material Food
        {
            get
            {
                if (s_Food != null) return s_Food;
                var sh = Shader.Find("WorldTour/Char12");
                if (sh == null) { sh = Shader.Find("Universal Render Pipeline/Lit"); Debug.Log("BAKE_FOOD no Char12 shader"); }
                s_Food = new Material(sh) { name = "bake22_food_runtime" }; s_OwnFood = true;
                return s_Food;
            }
            set { if (value == null) return; if (s_OwnFood) Kill(s_Food); s_Food = value; s_OwnFood = false; }
        }

        /// <summary>The room is going: its material goes with its bundle, so the next one asked for is made afresh.</summary>
        public static void ForgetFood() { if (!s_OwnFood) s_Food = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Wire() { s_Cache.Clear(); s_Food = null; s_OwnFood = false; if (BakeWire.Meshes == null) BakeWire.Meshes = new BakeFoodMeshes(); }

        public static int Cached { get { return s_Cache.Count; } }

        /// <summary>Frees the dough, tool and topping meshes (the room calls it when it unloads; pastry bodies are counted and free themselves).</summary>
        public static void FreeKept()
        {
            var gone = new List<string>();
            foreach (var kv in s_Cache) if (kv.Value.Keep || kv.Value.Uses <= 0) { Kill(kv.Value.Mesh); gone.Add(kv.Key); }
            foreach (var k in gone) s_Cache.Remove(k);
        }

        public static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }

        public static void Drop(string key)
        {
            Entry e;
            if (string.IsNullOrEmpty(key) || !s_Cache.TryGetValue(key, out e)) return;
            if (--e.Uses <= 0 && !e.Keep) { Kill(e.Mesh); s_Cache.Remove(key); }
        }

        /// <summary>A Unity mesh with what Char12 reads: colour = albedo, uv1.z = smoothness, uv2 = (detail scale, rim, soft wrap, glow).</summary>
        public static Mesh ToMesh(BakeFoodData d, string name)
        {
            var m = new Mesh { name = name };
            int n = d.V.Count;
            var uv0 = new List<Vector2>(n); var uv1 = new List<Vector4>(n); var uv2 = new List<Vector4>(n); var cols = new List<Color32>(n);
            for (int i = 0; i < n; i++)
            {
                uv0.Add(Vector2.zero);
                uv1.Add(new Vector4(0f, 0f, d.Surf[i].x, 0f));
                uv2.Add(new Vector4(1f, 0.10f, d.Surf[i].y, d.Glow));
                cols.Add(d.C[i]);
            }
            m.SetVertices(d.V); m.SetNormals(d.N); m.SetColors(cols); m.SetUVs(0, uv0); m.SetUVs(1, uv1); m.SetUVs(2, uv2);
            m.SetTriangles(d.T, 0);
            m.RecalculateBounds();
            return m;
        }

        static Entry Shared(string key, System.Func<BakeFoodData> make, bool keep)
        {
            Entry e;
            if (s_Cache.TryGetValue(key, out e) && e.Mesh != null) return e;
            var d = make();
            if (d == null) return null;
            s_Cache[key] = e = new Entry { Data = d, Mesh = ToMesh(d, "bake22_" + key), Keep = keep };
            return e;
        }

        static float Step(float bake) { return Mathf.Round(Mathf.Clamp(bake, 0f, 1.6f) * 20f) / 20f; }

        static string Key(string id, float bake, BakeFoodLookData look, bool low)
        {
            var k = id + "/" + Mathf.RoundToInt(bake * 20f) + (low ? "/low" : "/high");
            if (id == "baguette") foreach (var s in look.Slashes) k += "/" + Mathf.RoundToInt(s.x * 100f) + ":" + Mathf.RoundToInt(s.y);
            return k;
        }

        /// <summary>The case and the street window get the light mesh.</summary>
        public static bool IsSmallPlace(Transform parent)
        {
            for (var t = parent; t != null; t = t.parent)
                if (t.name.StartsWith("CaseSlot", System.StringComparison.Ordinal) || t.name.IndexOf("Window", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        public GameObject Pastry(string recipeId, string look, float bake, Transform parent)
        {
            var parsed = BakeFoodLookData.Parse(look);
            bool low = IsSmallPlace(parent);
            float b = Step(parsed.Bake >= 0f ? parsed.Bake : bake);
            var go = new GameObject("Pastry_" + recipeId);
            if (parent != null) go.transform.SetParent(parent, false);
            var p = go.AddComponent<BakeFoodPiece>();
            p.RecipeId = recipeId; p.Look = look ?? ""; p.Low = low; p.Key = "";
            p.Body = go.AddComponent<MeshFilter>();
            Skin(go);
            if (!Build(p, parsed, b)) { Debug.Log("BAKE_FOOD unknown recipe " + recipeId); Kill(go); return null; }
            if (parent != null && parent.name.StartsWith("CaseSlot", System.StringComparison.Ordinal)) FitSlot(go, p);
            return go;
        }

        static void Skin(GameObject go)
        {
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Food;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>A case place is 0.36 by 0.30 m: long things are shrunk to it, and the baguette lies slantwise.</summary>
        static void FitSlot(GameObject go, BakeFoodPiece p)
        {
            var s = p.Body.sharedMesh.bounds.size;
            bool loaf = p.RecipeId == "baguette";
            go.transform.localScale = Vector3.one * Mathf.Min(1f, loaf ? 0.42f / s.x : Mathf.Min(0.34f / s.x, 0.28f / s.z));
            if (loaf) go.transform.localRotation = Quaternion.Euler(0f, -32f, 0f);
        }

        static bool Build(BakeFoodPiece p, BakeFoodLookData look, float bake)
        {
            string key = Key(p.RecipeId, bake, look, p.Low);
            var e = Shared(key, () => BakeFoodShapes.Pastry(p.RecipeId, bake, look.Slashes, p.Low), false);
            if (e == null) return false;
            if (p.Key != key) { e.Uses++; Drop(p.Key); p.Key = key; }
            p.Body.sharedMesh = e.Mesh;
            p.Bake = bake;
            var top = BakeFoodShapes.Toppings(p.RecipeId, bake, e.Data, look, p.Low);
            Kill(p.Own); p.Own = null;
            if (top != null)
            {
                p.Own = ToMesh(top, "bake22_top");
                if (p.Top == null)
                {
                    var g = new GameObject("toppings"); g.transform.SetParent(p.transform, false);
                    p.Top = g.AddComponent<MeshFilter>(); Skin(g);
                }
                p.Top.sharedMesh = p.Own;
            }
            else if (p.Top != null) p.Top.sharedMesh = null;
            return true;
        }

        /// <summary>Changes the colour and the rise. Cheap to call every frame: nothing happens until the bake has moved by 0.05.</summary>
        public void SetBake(GameObject pastry, float bake)
        {
            if (pastry == null) return;
            var p = pastry.GetComponent<BakeFoodPiece>();
            if (p == null) return;
            float b = Step(bake);
            if (Mathf.Abs(b - p.Bake) < 0.001f) return;
            Build(p, BakeFoodLookData.Parse(p.Look), b);
        }

        public Mesh DoughBall() { var e = Shared("dough_ball", BakeFoodShapes.DoughBall, true); return e.Mesh; }
        public Mesh DoughSheet(float width, float depth, int layers)
        {
            string key = "sheet/" + Mathf.RoundToInt(width * 200f) + "/" + Mathf.RoundToInt(depth * 200f) + "/" + layers;
            return Shared(key, () => BakeFoodShapes.DoughSheet(Mathf.Round(width * 200f) / 200f, Mathf.Round(depth * 200f) / 200f, layers), true).Mesh;
        }
        public Mesh Triangle() { return Shared("triangle", BakeFoodShapes.Triangle, true).Mesh; }
        public Mesh Tool(string id) { var e = Shared("tool/" + id, () => BakeFoodShapes.Tool(id), true); return e == null ? null : e.Mesh; }
        public Mesh Topping(string id) { var e = Shared("topping/" + id, () => BakeFoodShapes.Topping(id, 0), true); return e == null ? null : e.Mesh; }
    }
}
