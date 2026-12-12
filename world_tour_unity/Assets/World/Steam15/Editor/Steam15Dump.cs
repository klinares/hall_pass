using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace WorldTour.World.Steam15.Editor
{
    public static class Steam15Dump
    {
        static Bounds B(Transform t) { var rs = t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) return new Bounds(t.position, Vector3.zero); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/World/Steam15/Steam15.unity", OpenSceneMode.Single);
            var sb = new StringBuilder();
            var root = GameObject.Find("Steam15").transform;
            foreach (Transform g in root)
            {
                var b = B(g); sb.AppendLine("GROUP " + g.name + " n=" + g.childCount + " x " + b.min.x.ToString("F1") + ".." + b.max.x.ToString("F1") + " y " + b.min.y.ToString("F1") + ".." + b.max.y.ToString("F1") + " z " + b.min.z.ToString("F1") + ".." + b.max.z.ToString("F1"));
                if (g.name == "Station" || g.name == "Factory" || g.name == "Square" || g.name == "StationEastHouse" || g.name == "FactoryYard")
                    foreach (Transform c in g) { var cb = B(c); sb.AppendLine("   " + c.name + " pos " + c.position.ToString("F1") + " rot " + c.eulerAngles.y.ToString("F0") + " x " + cb.min.x.ToString("F1") + ".." + cb.max.x.ToString("F1") + " y " + cb.min.y.ToString("F1") + ".." + cb.max.y.ToString("F1") + " z " + cb.min.z.ToString("F1") + ".." + cb.max.z.ToString("F1")); }
            }
            System.IO.File.WriteAllText("D:/repos/scratchbuild/steam15b/dump.txt", sb.ToString());
        }
    }
}
