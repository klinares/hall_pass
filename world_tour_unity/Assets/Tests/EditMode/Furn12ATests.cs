using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WorldTour.Core.Meta;

namespace WorldTour.Core.Tests
{
    /// <summary>
    /// Stage 12.4 (FURNA): the 28 new-look furniture pieces of seating, tables, beds, lamps, rugs and shelves.
    /// Each key has Assets/World/Art12/Home/Furniture/Resources/Furn12/furn12_&lt;key&gt;.prefab, inside its W x D cells, near its height H, no missing material.
    /// </summary>
    public sealed class Furn12ATests
    {
        const string Dir = "Assets/World/Art12/Home/Furniture/Resources/Furn12/";
        static readonly string[] Cats = { HomeCatalogue.Seating, HomeCatalogue.Tables, HomeCatalogue.Beds, HomeCatalogue.Lamps, HomeCatalogue.Rugs, HomeCatalogue.Shelves };

        static List<HomePiece> Mine() { return HomeCatalogue.All.Where(p => Cats.Contains(p.Category)).ToList(); }
        static string KeyOf(HomePiece p) { return p.Id.Substring(5); }
        static GameObject Load(HomePiece p) { return AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "furn12_" + KeyOf(p) + ".prefab"); }

        static Bounds BoundsOf(GameObject g)
        {
            bool first = true; var b = new Bounds();
            foreach (MeshFilter mf in g.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.name == "Glow12" || mf.name == "Pool12") continue;   // a lamp's halo and floor pool are soft light that spills past the cells, not the piece
                Bounds lb = mf.sharedMesh.bounds;
                var t = mf.transform;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 w = g.transform.InverseTransformPoint(t.TransformPoint(c));
                    if (first) { b = new Bounds(w, Vector3.zero); first = false; } else b.Encapsulate(w);
                }
            }
            return b;
        }

        [Test]
        public void TheCategoriesHold28Pieces()
        {
            Assert.AreEqual(28, Mine().Count);
        }

        [Test]
        public void EveryKeyHasAFurn12Prefab()
        {
            var missing = Mine().Where(p => Load(p) == null).Select(KeyOf).ToList();
            Assert.IsEmpty(missing, "no furn12 prefab for: " + string.Join(",", missing));
        }

        [Test]
        public void EveryPieceFitsItsFootprintAndHeight()
        {
            var bad = new List<string>();
            foreach (HomePiece p in Mine())
            {
                GameObject g = Load(p);
                Assert.IsNotNull(g, KeyOf(p));
                Bounds b = BoundsOf(g);
                float w = p.W * 0.5f, d = p.D * 0.5f;
                if (b.size.x > w + 0.011f || b.size.z > d + 0.011f) bad.Add(KeyOf(p) + " footprint " + b.size.x.ToString("0.000") + "x" + b.size.z.ToString("0.000") + " > " + w + "x" + d);
                if (b.size.y > p.H * 1.15f + 0.0001f) bad.Add(KeyOf(p) + " height " + b.size.y.ToString("0.000") + " > " + (p.H * 1.15f).ToString("0.000"));
                if (b.size.y < p.H * 0.45f) bad.Add(KeyOf(p) + " height " + b.size.y.ToString("0.000") + " is far under " + p.H);
                if (Mathf.Abs(b.center.x) > 0.06f || Mathf.Abs(b.center.z) > 0.06f) bad.Add(KeyOf(p) + " off centre " + b.center.x.ToString("0.00") + "," + b.center.z.ToString("0.00"));
                if (b.min.y < -0.002f || b.min.y > 0.02f) bad.Add(KeyOf(p) + " not on the floor, min y " + b.min.y.ToString("0.000"));
                if (g.transform.position != Vector3.zero || g.transform.localScale != Vector3.one) bad.Add(KeyOf(p) + " root is not at the origin with scale 1");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void WallPiecesSitOnTheWallPlane()
        {
            // none of the 28 is a wall piece (seating, tables, beds, lamps, rugs, shelves stand on the floor); if one ever is, its back must reach the wall plane at +z
            foreach (HomePiece p in Mine().Where(q => q.Layer == HomeLayer.Wall))
            {
                Bounds b = BoundsOf(Load(p));
                Assert.AreEqual(p.D * 0.25f, b.max.z, 0.05f, KeyOf(p));
            }
            Assert.AreEqual(0, Mine().Count(q => q.Layer == HomeLayer.Wall));
        }

        [Test]
        public void RugsLieFlatAndFloorPiecesHaveNoRugLayerSurprises()
        {
            foreach (HomePiece p in Mine().Where(q => q.Layer == HomeLayer.Rug))
            {
                Bounds b = BoundsOf(Load(p));
                Assert.Less(b.size.y, 0.0575f, KeyOf(p) + " rug too thick");
                Assert.Greater(b.size.y, 0.02f, KeyOf(p));
            }
        }

        [Test]
        public void NoMissingMaterialsOrMeshes()
        {
            var bad = new List<string>();
            foreach (HomePiece p in Mine())
            {
                GameObject g = Load(p);
                foreach (MeshRenderer r in g.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) { bad.Add(KeyOf(p) + " renderer without a mesh"); continue; }
                    if (r.sharedMaterials.Length < mf.sharedMesh.subMeshCount) bad.Add(KeyOf(p) + " fewer materials than submeshes");
                    foreach (Material m in r.sharedMaterials)
                    {
                        if (m == null) { bad.Add(KeyOf(p) + " null material"); continue; }
                        if (m.shader == null || m.shader.name.Contains("Hidden/InternalErrorShader")) bad.Add(KeyOf(p) + " broken shader on " + m.name);
                    }
                }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void LampsGlowWithoutARealTimeLight()
        {
            foreach (string key in new[] { "lamp_floor", "lamp_table", "lamp_globe", "lamp_star" })
            {
                GameObject g = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "furn12_" + key + ".prefab");
                Assert.IsNotNull(g, key);
                Assert.AreEqual(0, g.GetComponentsInChildren<Light>(true).Length, key + " must not carry a real-time light (the pipeline renders none)");
                bool glow = g.transform.Find("Mesh").GetComponent<MeshRenderer>().sharedMaterials.Any(m => m != null && m.IsKeywordEnabled("_EMISSION"));
                Assert.IsTrue(glow, key + " has no emissive material");
                Assert.IsNotNull(g.transform.Find("Glow12"), key + " halo");
                Assert.IsNotNull(g.transform.Find("Pool12"), key + " pool");
            }
        }

        [Test]
        public void VertexCountsAreReported()
        {
            var lines = new List<string>(); int total = 0, over = 0;
            foreach (HomePiece p in Mine())
            {
                int v = Load(p).GetComponentsInChildren<MeshFilter>(true).Sum(f => f.sharedMesh == null ? 0 : f.sharedMesh.vertexCount);
                total += v;
                if (v > 6000) over++;
                lines.Add(KeyOf(p) + "=" + v);
                Assert.Less(v, 12000, KeyOf(p) + " is far too heavy");
            }
            long bytes = 0; foreach (HomePiece q in Mine()) foreach (MeshFilter f in Load(q).GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) bytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(f.sharedMesh);
            Debug.Log("WT_FURN12A mesh_mb=" + (bytes / 1048576f).ToString("0.00") + " verts total=" + total + " over6k=" + over + " " + string.Join(" ", lines));
            Assert.Less(total, 110000);
        }
    }
}
