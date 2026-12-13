using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Dog16
{
    /// <summary>DOG16B: a cylinder mesh made in code, with no collider (CreatePrimitive(Cylinder) adds a CapsuleCollider, which the web build does not have). Same size as Unity's primitive: diameter 1, height 2 (y -1..1), so the same scales apply.</summary>
    public static class Dog16Disc
    {
        static Mesh s_Mesh;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { s_Mesh = null; }

        public static GameObject Make(string name, Transform parent)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = Shared();
            g.AddComponent<MeshRenderer>();
            return g;
        }

        public static Mesh Shared()
        {
            if (s_Mesh != null) return s_Mesh;
            const int n = 16; var v = new List<Vector3>(); var nr = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < n; i++)   // the side: one quad per segment
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0, Mathf.Sin(a0) * 0.5f), p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0, Mathf.Sin(a1) * 0.5f);
                int b = v.Count;
                v.Add(p0 + Vector3.down); v.Add(p0 + Vector3.up); v.Add(p1 + Vector3.up); v.Add(p1 + Vector3.down);
                Vector3 nm = (p0 + p1).normalized; for (int k = 0; k < 4; k++) nr.Add(nm);
                t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            for (int cap = 0; cap < 2; cap++)   // top and bottom
            {
                float y = cap == 0 ? 1f : -1f; int c = v.Count; v.Add(new Vector3(0, y, 0)); nr.Add(new Vector3(0, y, 0));
                for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; v.Add(new Vector3(Mathf.Cos(a) * 0.5f, y, Mathf.Sin(a) * 0.5f)); nr.Add(new Vector3(0, y, 0)); }
                for (int i = 0; i < n; i++) { int a = c + 1 + i, b = c + 1 + (i + 1) % n; if (cap == 0) t.AddRange(new[] { c, b, a }); else t.AddRange(new[] { c, a, b }); }
            }
            s_Mesh = new Mesh { name = "Dog16Disc" }; s_Mesh.SetVertices(v); s_Mesh.SetNormals(nr); s_Mesh.SetTriangles(t, 0); s_Mesh.RecalculateBounds();
            return s_Mesh;
        }
    }
}
