using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World.Gameplay
{
    /// <summary>BUILD37: the camera turns all the way round, and the daytime venues' south row of houses stands with sky between the houses and at both corners.
    /// A few of the venue's own houses are drawn once more, behind the gaps and in the corners. Same meshes, materials and lightmaps, no colliders, no shadows:
    /// nothing new to download, and nothing of it is in the arrival view. Logs WT_VENUE_CLOSE.</summary>
    public static class VenueClose37
    {
        public const string RootName = "VenueClose37";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        public static bool Wants(string scene) { return scene == "Place_Coffee12" || scene == "Place_Records12" || scene == "Place_Rec12"; }

        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Wants(scene.name)) Apply(scene);
            else if (scene.name == "Place_Festival12") Tents(scene);
        }

        /// <summary>The festival tents' backs and sides are plain cream cloth, grey in shade; a turned camera sees them. They take their own roof's striped cloth.</summary>
        public static void Tents(Scene scene)
        {
            int tents = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (r.name.IndexOf("Tent", System.StringComparison.Ordinal) < 0) continue;
                    Material[] m = r.sharedMaterials;
                    Material stripes = System.Array.Find(m, x => x != null && x.name.Contains("awn_"));
                    if (stripes == null) continue;
                    bool changed = false;
                    for (int i = 0; i < m.Length; i++) if (m[i] != null && m[i].name.Contains("cloth_cream")) { m[i] = stripes; changed = true; }
                    if (changed) { r.sharedMaterials = m; tents++; }
                }
            Debug.Log("WT_VENUE_CLOSE scene=" + scene.name + " tents=" + tents);
        }

        sealed class House { public readonly List<MeshRenderer> Parts = new List<MeshRenderer>(); public Bounds B; }

        public static void Apply(Scene scene)
        {
            var south = new SortedDictionary<string, House>(System.StringComparer.Ordinal);
            var ends = new SortedDictionary<string, House>(System.StringComparer.Ordinal);
            int batched = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == RootName) return;
                foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(false))
                {
                    Transform p = r.transform.parent;
                    if (p == null) continue;
                    var into = p.name.StartsWith("Fx_South", System.StringComparison.Ordinal) ? south : p.name == "Fx_FarW0" || p.name == "Fx_FarE0" ? ends : null;
                    if (into == null || !r.enabled) continue;
                    if (r.isPartOfStaticBatch) { batched++; continue; }
                    House h;
                    if (!into.TryGetValue(p.name, out h)) { into[p.name] = h = new House(); h.B = r.bounds; }
                    else h.B.Encapsulate(r.bounds);
                    h.Parts.Add(r);
                }
            }
            var row = new List<House>(south.Values);
            row.Sort((a, b) => a.B.center.x.CompareTo(b.B.center.x));
            if (row.Count == 0) { Debug.Log("WT_VENUE_CLOSE scene=" + scene.name + " houses=0 batched=" + batched); return; }
            var top = new GameObject(RootName).transform;
            SceneManager.MoveGameObjectToScene(top.gameObject, scene);
            int made = 0;
            // behind each gap of the south row: the house west of it, a house's depth further back
            for (int i = 0; i + 1 < row.Count; i++)
            {
                Bounds a = row[i].B, b = row[i + 1].B;
                if (b.min.x - a.max.x < 0.04f) continue;
                Copy(top, row[i], new Vector3((a.max.x + b.min.x) * 0.5f - a.center.x, 0f, -(a.size.z + 0.4f)));
                made++;
            }
            // the two corners, between the south row and the houses at the ends of the street
            foreach (House h in ends.Values)
            {
                float side = h.B.center.x < 0f ? -1f : 1f;
                House near = side < 0f ? row[0] : row[row.Count - 1];
                Copy(top, h, new Vector3(0f, 0f, near.B.max.z - 0.5f - h.B.min.z));
                made++;
            }
            Debug.Log("WT_VENUE_CLOSE scene=" + scene.name + " houses=" + row.Count + " added=" + made + " batched=" + batched);
        }

        static void Copy(Transform parent, House h, Vector3 move)
        {
            foreach (MeshRenderer src in h.Parts)
            {
                MeshFilter mf = src.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var go = new GameObject(src.name);
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(src.transform.position + move, src.transform.rotation);
                go.transform.localScale = src.transform.lossyScale;
                go.layer = src.gameObject.layer;
                go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = src.sharedMaterials;
                r.lightmapIndex = src.lightmapIndex; r.lightmapScaleOffset = src.lightmapScaleOffset;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.lightProbeUsage = src.lightProbeUsage;
            }
        }
    }
}
