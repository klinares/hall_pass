using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WorldTour.World
{
    /// <summary>
    /// ART-L: the two shop fronts made at run time (cafe, dog club) were plain slabs: blank panes, a blank door, planters with nothing in them. This adds window frames and glazing bars,
    /// two door panels and a knob, and low shrubs, as three merged meshes (one colour each) on the front's own material. No collider, obstacle or new asset. Off: LotTrim.On = false.
    /// </summary>
    public static class LotTrim
    {
        public static bool On = true;
        public const float Bar = 0.07f;

        static readonly Color Cream = new Color(0.98f, 0.95f, 0.88f), DarkWood = new Color(0.36f, 0.21f, 0.12f), Leaf = new Color(0.20f, 0.46f, 0.24f);

        sealed class Builder
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<int> T = new List<int>();

            public void Box(Vector3 c, Vector3 s, Quaternion q)
            {
                Vector3 h = s * 0.5f;
                Face(c, q, Vector3.forward, Vector3.right, Vector3.up, h.z, h.x, h.y);
                Face(c, q, Vector3.back, Vector3.left, Vector3.up, h.z, h.x, h.y);
                Face(c, q, Vector3.right, Vector3.back, Vector3.up, h.x, h.z, h.y);
                Face(c, q, Vector3.left, Vector3.forward, Vector3.up, h.x, h.z, h.y);
                Face(c, q, Vector3.up, Vector3.right, Vector3.forward, h.y, h.x, h.z);
                Face(c, q, Vector3.down, Vector3.right, Vector3.back, h.y, h.x, h.z);
            }

            void Face(Vector3 c, Quaternion q, Vector3 n, Vector3 r, Vector3 u, float d, float w, float h)
            {
                int i = V.Count;
                V.Add(c + q * (n * d - r * w - u * h)); V.Add(c + q * (n * d - r * w + u * h)); V.Add(c + q * (n * d + r * w + u * h)); V.Add(c + q * (n * d + r * w - u * h));
                Vector3 nn = q * n;
                for (int k = 0; k < 4; k++) N.Add(nn);
                // wound so that the face points along n (Unity: clockwise seen from outside)
                bool flip = Vector3.Dot(Vector3.Cross(V[i + 1] - V[i], V[i + 2] - V[i]), nn) < 0f;
                if (flip) { T.Add(i); T.Add(i + 2); T.Add(i + 1); T.Add(i); T.Add(i + 3); T.Add(i + 2); }
                else { T.Add(i); T.Add(i + 1); T.Add(i + 2); T.Add(i); T.Add(i + 2); T.Add(i + 3); }
            }
        }

        /// <summary>Pure: how many boxes each of the three meshes gets (frames and bars and knob; door panels; shrub clumps).</summary>
        public static int[] Counts(int windows, int planters) { return new[] { windows * 6 + 1, 2, planters * 3 }; }

        /// <summary>All in the lot's own frame, the street toward -z. Windows and door: the centre of the existing box, with its front face's z; width and height as built.</summary>
        public static void Add(Transform lot, Material mat, float windowX, float windowY, Vector2 window, float windowFaceZ, float doorH, float doorW, float doorFaceZ, float planterX, float planterTop)
        {
            if (!On || lot == null || mat == null) return;
            var cream = new Builder(); var wood = new Builder(); var leaf = new Builder();
            float z = windowFaceZ - 0.02f, w = window.x, h = window.y;
            foreach (float s in new[] { -1f, 1f })
            {
                var c = new Vector3(s * windowX, windowY, z);
                cream.Box(c + new Vector3(0f, h * 0.5f, 0f), new Vector3(w + Bar * 2f, Bar, 0.06f), Quaternion.identity);
                cream.Box(c + new Vector3(0f, -h * 0.5f, 0f), new Vector3(w + Bar * 2f, Bar, 0.06f), Quaternion.identity);
                cream.Box(c + new Vector3(-w * 0.5f, 0f, 0f), new Vector3(Bar, h, 0.06f), Quaternion.identity);
                cream.Box(c + new Vector3(w * 0.5f, 0f, 0f), new Vector3(Bar, h, 0.06f), Quaternion.identity);
                cream.Box(c, new Vector3(Bar * 0.6f, h, 0.04f), Quaternion.identity);
                cream.Box(c + new Vector3(0f, h * 0.16f, 0f), new Vector3(w, Bar * 0.6f, 0.04f), Quaternion.identity);
                for (int i = 0; i < 3; i++)
                    leaf.Box(new Vector3(s * planterX + (i - 1) * 0.2f, planterTop + (i == 1 ? 0.14f : 0.09f), -0.55f), Vector3.one * (i == 1 ? 0.32f : 0.24f), Quaternion.Euler(35f, 45f + i * 20f, 20f));
            }
            wood.Box(new Vector3(0f, doorH * 0.73f, doorFaceZ - 0.012f), new Vector3(doorW * 0.66f, doorH * 0.34f, 0.025f), Quaternion.identity);
            wood.Box(new Vector3(0f, doorH * 0.26f, doorFaceZ - 0.012f), new Vector3(doorW * 0.66f, doorH * 0.36f, 0.025f), Quaternion.identity);
            cream.Box(new Vector3(doorW * 0.36f, doorH * 0.48f, doorFaceZ - 0.04f), new Vector3(0.09f, 0.09f, 0.08f), Quaternion.Euler(0f, 0f, 45f));
            Make(lot, "Trim_frames", cream, mat, Cream);
            Make(lot, "Trim_door", wood, mat, DarkWood);
            Make(lot, "Trim_shrubs", leaf, mat, Leaf);
        }

        static void Make(Transform lot, string name, Builder b, Material mat, Color tint)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(b.V); mesh.SetNormals(b.N); mesh.SetTriangles(b.T, 0);
            mesh.SetUVs(0, new Vector2[b.V.Count]);
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(lot, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            var pb = new MaterialPropertyBlock();
            pb.SetColor("_BaseColor", tint); pb.SetColor("_Color", tint);
            r.SetPropertyBlock(pb);
            go.AddComponent<OwnedMesh>().Mesh = mesh;
        }
    }

    /// <summary>ART-L: a mesh made in code goes with the object that shows it.</summary>
    public sealed class OwnedMesh : MonoBehaviour
    {
        public Mesh Mesh;
        void OnDestroy() { if (Mesh != null) Destroy(Mesh); }
    }
}
