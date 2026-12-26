using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace WorldTour.World.Bake22
{
    /// <summary>BAKE22: her newest pastries in the bakery's street window, built once per visit to the hub: no lights, no shadows, no colliders, the meshes' own materials (the plain one where there is none).
    /// The window bay (Town12Builder.Shell) has its glass at z = front + 0.22 and the cake stands behind z = front + 0.55, so the shelf stands between them.</summary>
    public static class BakeWindow
    {
        public const float ShelfY = 1.16f, ShelfZ = 0.30f, Slot = 0.72f, FirstX = -2.35f, Width = 0.70f, Depth = 0.48f, Lean = 38f;

        /// <summary>Slot i (0 = newest, at the door side) in the world.</summary>
        public static Vector3 SlotAt(float buildingX, int i)
        {
            return new Vector3(buildingX + BakeWindow36.X(i), Bake22Host.Kerb + ShelfY, Bake22Host.FrontZ + BakeWindow36.ShelfZ);   // POL36
        }

        public static GameObject Build(BakeState st, float buildingX, Material plain, Scene scene)
        {
            foreach (Mesh m in s_Lit) if (m != null) Object.Destroy(m);
            s_Lit.Clear();
            if (st == null || st.Window.Count == 0 || BakeWire.Meshes == null) return null;
            var root = new GameObject("Bake22Window");
            SceneManager.MoveGameObjectToScene(root, scene);
            int made = 0;
            for (int i = 0; i < BakeWindow36.Count(st.Window.Count); i++)
            {
                var holder = new GameObject("Shown" + i).transform;
                holder.SetParent(root.transform, false);
                GameObject p = BakeWire.Meshes.Pastry(st.Window[i].Recipe, st.Window[i].Look, 1f, holder);
                if (p == null) { Object.Destroy(holder.gameObject); continue; }
                Dress(holder.gameObject, plain);
                Fit(holder, SlotAt(buildingX, i), BakeWindow36.Width * BakeLater.WindowShare(st.Window[i].Recipe), BakeWindow36.Depth * BakeLater.WindowShare(st.Window[i].Recipe));   // BAKES31
                OverGlass(holder.gameObject);
                // long thin things vanish from the street: a plumper one in the window; the others stand a little taller too
                holder.localScale = Vector3.Scale(holder.localScale, st.Window[i].Recipe == "baguette" || st.Window[i].Recipe == "eclair" ? new Vector3(1f, 2.1f, 1.8f) : new Vector3(1f, 1.35f, 1.1f));
                holder.RotateAround(SlotAt(buildingX, i), Vector3.right, -Lean);   // leaned toward the street, so its top shows
                made++;
            }
            if (made > 0 && plain != null)
            {
                var shelf = GameObject.CreatePrimitive(PrimitiveType.Cube); shelf.name = "Shelf";
                var col = shelf.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
                shelf.transform.SetParent(root.transform, false);
                shelf.transform.position = new Vector3(buildingX + BakeWindow36.ShelfMid, Bake22Host.Kerb + ShelfY - 0.025f, Bake22Host.FrontZ + BakeWindow36.ShelfZ);
                shelf.transform.localScale = new Vector3(BakeWindow36.ShelfLength, 0.05f, BakeWindow36.Depth + 0.04f);
                shelf.GetComponent<Renderer>().sharedMaterial = plain;
                Dress(shelf, plain);
            }
            Debug.Log("B22_WINDOW pastries=" + made);
            return root;
        }

        /// <summary>The shop glass is tinted and washed the pastries out: they are drawn just after it (still hidden by whatever really stands in front).</summary>
        static void OverGlass(GameObject g)
        {
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
            {
                Material m = r.sharedMaterial;
                if (m == null) continue;
                if (s_Front == null || s_Front.shader != m.shader) { s_Front = new Material(m) { name = "bake22_window", renderQueue = 3010 }; }
                r.sharedMaterial = s_Front;
            }
            // and lit from inside, as a shop window is: a copy of each mesh with Char12's own glow (uv2.w), since the night street left them brown
            foreach (MeshFilter f in g.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null || !f.sharedMesh.isReadable) continue;
                Mesh copy = Object.Instantiate(f.sharedMesh);
                var uv = new List<Vector4>(); copy.GetUVs(2, uv);
                for (int k = 0; k < uv.Count; k++) { Vector4 v = uv[k]; v.w = 0.7f; uv[k] = v; }
                copy.SetUVs(2, uv);
                f.sharedMesh = copy; s_Lit.Add(copy);
            }
        }
        static Material s_Front;
        static readonly List<Mesh> s_Lit = new List<Mesh>();

        static void Dress(GameObject g, Material plain)
        {
            foreach (Collider c in g.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (r.sharedMaterial == null) r.sharedMaterial = plain;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        /// <summary>Scales what is under the holder to fit w by d and stands it on <paramref name="at"/> (world).</summary>
        public static void Fit(Transform holder, Vector3 at, float w, float d)
        {
            holder.position = at; holder.rotation = Quaternion.identity; holder.localScale = Vector3.one;
            Bounds b = new Bounds(); bool any = false;
            foreach (Renderer r in holder.GetComponentsInChildren<Renderer>(true)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (!any) return;
            float s = Mathf.Min(w / Mathf.Max(1e-4f, b.size.x), d / Mathf.Max(1e-4f, b.size.z));
            Vector3 foot = new Vector3(b.center.x, b.min.y, b.center.z) - at;
            holder.localScale = new Vector3(s, s, s);
            holder.position = at - foot * s;
        }
    }
}
