// CAM360B: read-only probe of the town scenes (never saved).
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Cam360Probe
{
    // isolated horizontal quads (2 triangles sharing an edge, nothing else on those 4 points) low to the ground in the part of the town around the start
    public static void Quads() { try { QuadsInner(); } catch (System.Exception e) { Debug.LogError("WT_CAM360PROBE failed: " + e); } finally { EditorApplication.Exit(0); } }
    static void QuadsInner()
    {
        var sb = new StringBuilder();
        foreach (string p in new[] { "Assets/World/Scenes/Hub12.unity", "Assets/World/Season/Christmas/Hub12_Xmas.unity" })
        {
            var sc = EditorSceneManager.OpenScene(p, OpenSceneMode.Single);
            sb.AppendLine("=== " + p);
            foreach (var root in sc.GetRootGameObjects())
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    var m = mf.sharedMesh; var r = mf.GetComponent<Renderer>(); if (m == null || r == null) continue;
                    var vs = m.vertices; var l2w = mf.transform.localToWorldMatrix;
                    for (int s = 0; s < m.subMeshCount; s++)
                    {
                        var tr = m.GetTriangles(s); string mat = (r.sharedMaterials.Length > s && r.sharedMaterials[s] != null) ? r.sharedMaterials[s].name : "?";
                        // components by union over quantised vertex positions
                        var key = new Dictionary<Vector3Int, int>(); var parent = new List<int>();
                        System.Func<int, int> find = null; find = x => parent[x] == x ? x : (parent[x] = find(parent[x]));
                        var tk = new int[tr.Length];
                        for (int i = 0; i < tr.Length; i++)
                        {
                            Vector3 w = l2w.MultiplyPoint3x4(vs[tr[i]]); var q = new Vector3Int(Mathf.RoundToInt(w.x * 50), Mathf.RoundToInt(w.y * 50), Mathf.RoundToInt(w.z * 50));
                            int id; if (!key.TryGetValue(q, out id)) { id = parent.Count; parent.Add(id); key[q] = id; }
                            tk[i] = id;
                        }
                        for (int i = 0; i < tr.Length; i += 3) { int a = find(tk[i]), b = find(tk[i + 1]), c = find(tk[i + 2]); parent[b] = a; parent[find(c)] = a; }
                        var tris = new Dictionary<int, List<int>>();
                        for (int i = 0; i < tr.Length; i += 3) { int root0 = find(tk[i]); if (!tris.ContainsKey(root0)) tris[root0] = new List<int>(); tris[root0].Add(i); }
                        foreach (var kv in tris)
                        {
                            if (kv.Value.Count != 2) continue;
                            Bounds bb = new Bounds(); bool first = true; float ny = 0;
                            foreach (int i in kv.Value) for (int k = 0; k < 3; k++) { Vector3 w = l2w.MultiplyPoint3x4(vs[tr[i + k]]); if (first) { bb = new Bounds(w, Vector3.zero); first = false; } else bb.Encapsulate(w); }
                            Vector3 a0 = l2w.MultiplyPoint3x4(vs[tr[kv.Value[0]]]), a1 = l2w.MultiplyPoint3x4(vs[tr[kv.Value[0] + 1]]), a2 = l2w.MultiplyPoint3x4(vs[tr[kv.Value[0] + 2]]);
                            ny = Mathf.Abs(Vector3.Cross(a1 - a0, a2 - a0).normalized.y);
                            if (ny > 0.9f && bb.size.x * bb.size.z > 0.4f && bb.center.y < 0.6f && bb.center.y > -0.2f)
                                sb.AppendLine(mf.name + " mat=" + mat + " ctr=" + bb.center.ToString("0.00") + " size=" + bb.size.ToString("0.00"));
                        }
                    }
                }
        }
        File.WriteAllText("D:/repos/scratchbuild/cam360/logs/probe_quads.txt", sb.ToString());
        Debug.Log("WT_CAM360PROBE quads done");
    }

    // CAM360C: what stands in a box (x 25..75, z -50..-8) of Hub12, and every very large renderer (ground, backdrop)
    public static void Area() { try { AreaInner(); } catch (System.Exception e) { Debug.LogError("WT_CAM360PROBE failed: " + e); } finally { EditorApplication.Exit(0); } }
    static void AreaInner()
    {
        var sb = new StringBuilder();
        var sc = EditorSceneManager.OpenScene("Assets/World/Scenes/Hub12.unity", OpenSceneMode.Single);
        var box = new Bounds(new Vector3(50f, 5f, -29f), new Vector3(50f, 40f, 42f));
        foreach (var root in sc.GetRootGameObjects())
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var b = r.bounds; string mats = ""; foreach (var m in r.sharedMaterials) mats += (m != null ? m.name : "?") + ",";
                var mf = r.GetComponent<MeshFilter>(); string mn = mf != null && mf.sharedMesh != null ? mf.sharedMesh.name + " v=" + mf.sharedMesh.vertexCount : "";
                if (b.size.x > 90f || b.size.z > 90f) sb.AppendLine("BIG " + r.gameObject.name + " ctr=" + b.center.ToString("0.0") + " size=" + b.size.ToString("0.0") + " mats=" + mats + " " + mn);
                else if (box.Intersects(b) && b.size.magnitude < 60f) sb.AppendLine("BOX " + GetPath(r.transform) + " ctr=" + b.center.ToString("0.0") + " size=" + b.size.ToString("0.0") + " mats=" + mats + " " + mn);
            }
        File.WriteAllText("D:/repos/scratchbuild/cam360/logs/probe_area.txt", sb.ToString());
        Debug.Log("WT_CAM360PROBE area done");
    }
    static string GetPath(Transform t) { string s = t.name; for (int i = 0; i < 2 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; } return s; }

    // CAM360D: the venue and interior scenes: where she starts, her walk bounds, the follow offset, the Cam12 preset and the extent of what is drawn
    public static void Venues() { try { VenuesInner(); } catch (System.Exception e) { Debug.LogError("WT_CAM360PROBE failed: " + e); } finally { EditorApplication.Exit(0); } }
    static void VenuesInner()
    {
        var sb = new StringBuilder();
        string[] names = { "Place_Coffee12", "Place_Records12", "Place_Rec12", "Place_Rooftop12", "Place_Club12", "Place_Theater12", "Place_Festival12", "Place_Arena12", "Interior12_Boutique", "Interior12_Furniture", "Interior12_Music", "Interior12_Pets", "Home12" };
        foreach (string n in names)
        {
            var sc = EditorSceneManager.OpenScene("Assets/World/Scenes/" + n + ".unity", OpenSceneMode.Single);
            var pl = Object.FindFirstObjectByType<WorldTour.World.PlayerController>(FindObjectsInactive.Include);
            var fc = Object.FindFirstObjectByType<WorldTour.World.FollowCamera>(FindObjectsInactive.Include);
            Bounds all = new Bounds(); bool first = true; int rend = 0, fade = 0, big = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (r.transform.root.name == "Player") continue; rend++;
                Bounds b = r.bounds; if (b.size.x > 150f || b.size.z > 150f) { big++; continue; }
                if (fc != null && fc.CanFade(r, b)) fade++;
                if (first) { all = b; first = false; } else all.Encapsulate(b);
            }
            var p12 = WorldTour.World.Cam12.For(n);
            sb.AppendLine(n + " player=" + (pl != null ? pl.transform.position.ToString("0.0") + " bounds=" + pl.bounds : "none") + " follow=" + (fc != null ? "off=" + fc.offset.ToString("0.0") + " tilt=" + fc.tiltUp + " clearR=" + fc.clearRadius : "none") + " cam12=" + p12.name + " ky=" + p12.ky + " kz=" + p12.kz + " tilt=" + p12.tilt
                + " drawn x " + all.min.x.ToString("0") + ".." + all.max.x.ToString("0") + " y " + all.min.y.ToString("0") + ".." + all.max.y.ToString("0") + " z " + all.min.z.ToString("0") + ".." + all.max.z.ToString("0") + " renderers=" + rend + " fadeable=" + fade + " big=" + big);
        }
        System.IO.File.WriteAllText("D:/repos/scratchbuild/cam360/logs/probe_venues.txt", sb.ToString());
        Debug.Log("WT_CAM360PROBE venues done");
    }
}
