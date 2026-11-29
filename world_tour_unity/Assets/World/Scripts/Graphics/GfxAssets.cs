using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Graphics
{
    /// <summary>
    /// Phase 11A: the graphics pass's shared materials, loaded from Resources/WorldGfx (made by the editor script GfxKit.CreateAssets;
    /// being in Resources is also what puts their shaders in the web build). Meshes are made in code. Nothing here is copied per object:
    /// every blob shadow, lamp pool and particle of a kind shares one material, so the SRP batcher keeps them cheap.
    /// </summary>
    public static class GfxAssets
    {
        public const string Folder = "WorldGfx/";
        public const string Blob = "gfx_blob", LampPool = "gfx_lamp_pool", Bulb = "gfx_bulb", WindowLit = "gfx_window_lit", WindowLit2 = "gfx_window_lit2",
            Water = "gfx_water", Sway = "gfx_sway", Sky = "gfx_sky", Dot = "gfx_particle_dot", Leaf = "gfx_particle_leaf", Chip = "gfx_particle_chip";

        static readonly Dictionary<string, Material> s_Mats = new Dictionary<string, Material>();
        static readonly HashSet<string> s_Missing = new HashSet<string>();
        static Mesh s_Quad, s_Sphere;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Mats.Clear(); s_Missing.Clear(); s_BlobMat = null; s_PoolMat = null; s_Tinted.Clear(); }

        /// <summary>A shared material by name, or null (logged once) when the asset is missing.</summary>
        public static Material Mat(string name)
        {
            Material m;
            if (s_Mats.TryGetValue(name, out m) && m != null) return m;
            m = Resources.Load<Material>(Folder + name);
            if (m == null) { if (s_Missing.Add(name)) Debug.LogWarning("[gfx] missing material Resources/" + Folder + name); return null; }
            s_Mats[name] = m;
            return m;
        }

        static Material s_BlobMat, s_PoolMat;

        /// <summary>
        /// The contact shadow and lamp pool materials, set up in code on a runtime copy (the web build did not draw them from the asset's
        /// own values: same shader and mesh, but only copies with every property set in code showed). Multiply for the shadow, additive for the pool.
        /// </summary>
        public static Material Disc(bool pool)
        {
            Material have = pool ? s_PoolMat : s_BlobMat;
            if (have != null) return have;
            Material src = Mat(pool ? LampPool : Blob);
            if (src == null) return null;
            var m = new Material(src) { name = (pool ? LampPool : Blob) + " (runtime)" };
            m.SetColor("_Color", pool ? new Color(1f, 0.78f, 0.38f, 1f) : new Color(0.42f, 0.36f, 0.58f, 0.85f));
            if (pool) s_PoolMat = m; else s_BlobMat = m;
            return m;
        }

        static readonly Dictionary<string, Material> s_Tinted = new Dictionary<string, Material>();

        /// <summary>A runtime copy of a shared material with one color property set in code (cached by name and color; the code, not the asset, decides the look).</summary>
        public static Material Tinted(string name, string prop, Color c)
        {
            string key = name + prop + c;
            Material m;
            if (s_Tinted.TryGetValue(key, out m) && m != null) return m;
            Material src = Mat(name);
            if (src == null) return null;
            m = new Material(src) { name = name + " (runtime)" };
            m.SetColor(prop, c);
            s_Tinted[key] = m;
            return m;
        }

        /// <summary>A 1 x 1 quad lying flat (in XZ, facing up), centred on the origin, UV 0..1.</summary>
        public static Mesh FlatQuad
        {
            get
            {
                if (s_Quad != null) return s_Quad;
                s_Quad = new Mesh { name = "GfxFlatQuad" };
                s_Quad.vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f) };
                s_Quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                s_Quad.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
                s_Quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                s_Quad.bounds = new Bounds(Vector3.zero, new Vector3(1, 0.1f, 1));
                return s_Quad;
            }
        }

        /// <summary>A small UV sphere of radius 0.5 made in code (CreatePrimitive would add a SphereCollider, which the web build strips).</summary>
        public static Mesh Sphere
        {
            get
            {
                if (s_Sphere != null) return s_Sphere;
                const int lon = 12, lat = 8;
                var v = new List<Vector3>();
                var n = new List<Vector3>();
                var tri = new List<int>();
                for (int y = 0; y <= lat; y++)
                {
                    float a = Mathf.PI * y / lat;
                    for (int x = 0; x <= lon; x++)
                    {
                        float b = 2f * Mathf.PI * x / lon;
                        var d = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                        v.Add(d * 0.5f); n.Add(d);
                    }
                }
                for (int y = 0; y < lat; y++)
                    for (int x = 0; x < lon; x++)
                    {
                        int i = y * (lon + 1) + x;
                        tri.Add(i); tri.Add(i + 1); tri.Add(i + lon + 1);
                        tri.Add(i + 1); tri.Add(i + lon + 2); tri.Add(i + lon + 1);
                    }
                s_Sphere = new Mesh { name = "GfxSphere" };
                s_Sphere.SetVertices(v); s_Sphere.SetNormals(n); s_Sphere.SetTriangles(tri, 0);
                s_Sphere.RecalculateBounds();
                return s_Sphere;
            }
        }

        /// <summary>A child that draws <paramref name="mat"/> on <paramref name="mesh"/>, no shadows, no collider.</summary>
        public static GameObject Drawn(string name, Transform parent, Mesh mesh, Material mat)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return g;
        }
    }
}
