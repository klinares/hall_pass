using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WorldTour.Core.Meta;

namespace WorldTour.Core.Tests
{
    /// <summary>
    /// Stage 12.4 (FURNB): the plants, posters, bellatrix, decor and stage pieces in the new look. Every key has a Furn12 prefab, its bounds fit the W x D cells and height H
    /// plus 15 percent, a wall piece sits on the wall plane, no material is missing, and the vertex counts are reported (WT_FURN12B verts ...).
    /// </summary>
    public class Furn12BTests
    {
        const string Dir = "Assets/World/Art12/Home/Furniture/Resources/Furn12/furn12_";
        static readonly string[] Cats = { HomeCatalogue.Plants, HomeCatalogue.Posters, HomeCatalogue.Riff, HomeCatalogue.Decor, HomeCatalogue.Stage };

        static IEnumerable<HomePiece> Mine() { return HomeCatalogue.All.Where(p => Cats.Contains(p.Category)); }
        static string KeyOf(HomePiece p) { return p.Id.Substring("furn:".Length); }

        static Bounds BoundsOf(GameObject g)
        {
            Bounds b = default; bool first = true;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (r.gameObject.name == "Contact") continue;
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            Assert.IsFalse(first, g.name + " has no renderer");
            return b;
        }

        [Test]
        public void OwnsThirtyTwoKeys_AndEachHasAFurn12Prefab()
        {
            var keys = Mine().ToList();
            Assert.AreEqual(32, keys.Count, "plants 7 + posters 6 + bellatrix 5 + decor 9 + stage 5");
            foreach (HomePiece p in keys)
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(Dir + KeyOf(p) + ".prefab"), "missing furn12_" + KeyOf(p));
        }

        [Test]
        public void BoundsFitTheFootprintAndHeight_AndWallPiecesSitOnTheWall()
        {
            var bad = new System.Collections.Generic.List<string>();
            foreach (HomePiece p in Mine())
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + KeyOf(p) + ".prefab");
                Assert.IsNotNull(prefab, KeyOf(p));
                var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                try
                {
                    g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity;
                    Bounds b = BoundsOf(g);
                    string who = KeyOf(p) + " bounds " + b.min.ToString("F2") + " " + b.max.ToString("F2");
                    if (!((b.size.x) <= p.W * 0.5f + 0.02f)) bad.Add(who + " width" + " " + (b.size.x));
                    if (!((b.size.z) <= p.D * 0.5f + 0.02f)) bad.Add(who + " depth" + " " + (b.size.z));
                    if (!((b.max.y) <= p.H * 1.15f + (p.Layer == HomeLayer.Wall ? 0.25f : 0.02f))) bad.Add(who + " height" + " " + (b.max.y));
                    if (!((b.max.y) >= p.H * 0.5f)) bad.Add(who + " too low" + " " + (b.max.y));
                    if (!((Mathf.Abs(b.center.x)) <= 0.15f)) bad.Add(who + " pivot x" + " " + (Mathf.Abs(b.center.x)));
                    if (p.Layer == HomeLayer.Wall)
                    {
                        if (!((b.max.z) >= 0.2f)) bad.Add(who + " not on the wall" + " " + (b.max.z));
                        if (!((b.max.z) <= 0.26f)) bad.Add(who + " through the wall" + " " + (b.max.z));
                        if (!((b.min.z) >= -0.27f)) bad.Add(who + " too deep" + " " + (b.min.z));
                    }
                    else
                    {
                        if (!((Mathf.Abs(b.center.z)) <= 0.15f)) bad.Add(who + " pivot z" + " " + (Mathf.Abs(b.center.z)));
                        if (!((b.min.y) >= -0.01f)) bad.Add(who + " below the floor" + " " + (b.min.y));
                        if (!((b.min.y) <= 0.05f)) bad.Add(who + " floating" + " " + (b.min.y));
                    }
                }
                finally { Object.DestroyImmediate(g); }
            }
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        [Test]
        public void NoMissingMaterialsOrMeshes()
        {
            foreach (HomePiece p in Mine())
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + KeyOf(p) + ".prefab");
                Assert.IsNotNull(prefab, KeyOf(p));
                foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true)) Assert.IsNotNull(mf.sharedMesh, KeyOf(p) + " mesh");
                foreach (var r in prefab.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Assert.Greater(r.sharedMaterials.Length, 0, KeyOf(p));
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null && r.gameObject.name != "Contact")
                        Assert.AreEqual(mf.sharedMesh.subMeshCount, r.sharedMaterials.Length, KeyOf(p) + " submeshes vs materials");
                    foreach (var m in r.sharedMaterials) { Assert.IsNotNull(m, KeyOf(p) + " null material"); Assert.IsNotNull(m.shader, KeyOf(p) + " " + m.name + " no shader"); Assert.AreNotEqual("Hidden/InternalErrorShader", m.shader.name, KeyOf(p) + " " + m.name); }
                }
            }
        }

        [Test]
        public void VertexCounts_AreReported_AndNoPieceIsHuge()
        {
            int total = 0, over = 0;
            var lines = new List<string>();
            foreach (HomePiece p in Mine())
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + KeyOf(p) + ".prefab");
                Assert.IsNotNull(prefab, KeyOf(p));
                int v = 0;
                foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true)) if (mf.gameObject.name != "Contact") v += mf.sharedMesh.vertexCount;
                total += v; if (v > 6000) over++;
                lines.Add(KeyOf(p) + "=" + v + (v > 6000 ? "(over 6k)" : ""));
                Assert.LessOrEqual(v, 9000, KeyOf(p) + " vertex count");
            }
            Debug.Log("WT_FURN12B verts total=" + total + " over6k=" + over + " " + string.Join(", ", lines));
            Assert.LessOrEqual(total, 130000, "the whole B set stays modest for the download budget");
        }
    }
}
