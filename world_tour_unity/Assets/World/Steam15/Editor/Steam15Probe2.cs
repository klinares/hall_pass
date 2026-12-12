using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace WorldTour.World.Steam15.Editor
{
    public static partial class Steam15Builder
    {
        /// <summary>15C: sizes, facing and sub-parts of the pack's sign prefabs (read only).</summary>
        public static void ProbeSigns()
        {
            var sb = new StringBuilder();
            foreach (var n in new[] { "Poster_01", "Poster_03", "Poster_07", "Street_Signboard_01", "Street_Signboard_02", "Factory_Signboard" })
            {
                string p = Find(n, "Prefabs"); if (p == null) { sb.AppendLine(n + " not found"); continue; }
                var g = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(p)); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var b = RB(g.transform); sb.AppendLine(n + " bounds center " + b.center + " size " + b.size + " pivotToMin " + (g.transform.position - b.min));
                foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = r.GetComponent<MeshFilter>(); var m = mf != null ? mf.sharedMesh : null; Vector3 nrm = Vector3.zero; if (m != null && m.normals.Length > 0) nrm = r.transform.TransformDirection(m.normals[0]);
                    sb.AppendLine("   " + r.name + " size " + r.bounds.size + " center " + r.bounds.center + " verts " + (m != null ? m.vertexCount : 0) + " n0 " + nrm + " mats " + r.sharedMaterials.Length + " " + (r.sharedMaterial != null ? r.sharedMaterial.name : ""));
                }
                Object.DestroyImmediate(g);
            }
            System.IO.File.WriteAllText("D:/repos/scratchbuild/steam15b/probe_signs.txt", sb.ToString());
            Debug.Log("S15C probe done");
        }
    }
}
