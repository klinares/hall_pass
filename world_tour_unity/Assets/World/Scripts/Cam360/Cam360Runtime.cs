using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World
{
    /// <summary>
    /// Stage CAM360E: a voxel map made when the place is entered, for a place that is not measured in the Editor. Brasswick (Steam15) is the one: it runs from its scene bundle, so nothing is added to the
    /// bundle and the map follows whatever the scene holds. Every mesh renderer in the place becomes the oriented box of its mesh (so a rotated pipe or wall is its own thin box, not the big box round it);
    /// flat things (under 0.8 m), poles and trunks (under 1.2 m across), big grounds and domes, see-through things, her and the crew are left out, as the Editor measure leaves them out.
    /// </summary>
    public static class Cam360Runtime
    {
        public const string Brasswick = "Steam15";
        public static bool Wants(string scene) { return scene == Brasswick; }

        /// <summary>Is this renderer one the map is made from (the filter of <see cref="Build"/>)?</summary>
        public static bool Keep(MeshRenderer r, string scene)
        {
            if (r == null || !r.enabled || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) return false;
            var go = r.gameObject;
            if (go.scene.name != scene) return false;   // her, the dog and the camera carried over are in the persistent scene
            Bounds wb = r.bounds;
            if (wb.size.y < 0.8f || (wb.size.x < 1.2f && wb.size.z < 1.2f) || wb.size.x > 160f || wb.size.z > 160f || wb.size.y > 90f) return false;
            if (go.name.StartsWith("Text_", StringComparison.Ordinal)) return false;
            if (go.name.EndsWith("Blobs", StringComparison.Ordinal)) return false;   // BUILD26: Lite's one mesh of contact shadows spans the town and, with a figure up high, filled it solid for the lens
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return false;
            if (!FirstLod(r)) return false;   // CAM360H: LOD1, LOD2 of the same thing are the same box again
            var mats = r.sharedMaterials; bool solid = mats.Length == 0;
            for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].renderQueue < 3000) { solid = true; break; }
            return solid;
        }

        static bool FirstLod(Renderer r)
        {
            var lg = r.GetComponentInParent<LODGroup>();
            if (lg == null) return true;
            LOD[] lods = lg.GetLODs();
            for (int i = 1; i < lods.Length; i++) foreach (var x in lods[i].renderers) if (x == r) return false;
            return true;
        }

        // CAM360H: a big mesh that she can walk about inside (a train shed roof on its posts, an arch, a canopy) is not a solid block: its box is filled only in its top band over
        // the ground she can stand on; where the ground is blocked (the posts, the walls) the box stays full. The pack's meshes are not readable in a build, so the floor plan says what is hollow.
        // Evidence (t_h3b): she walked under Steam15/Station/Railway_Station_Roof_01 (box x 13.6..30.4, y 0.2..13.8, z 19.9..24.0); every cell of it was set, so the lens was held at 1.3 m and turned round.
        public const float HollowMinSide = 3f, HollowMinHeight = 2.5f, HollowMinOpen = 0.4f, BandMin = 2f, BandShare = 0.3f;
        static bool Walkable(float x, float z) { return !Obstacle.IsBlocked(new Vector3(x, 0f, z), 0f); }

        /// <summary>The half size, in the mesh's own space, of the box a renderer fills: its mesh bounds plus half a cell of room, so a thin wall never slips between two voxel centres.</summary>
        static Vector3 Ext(MeshRenderer r, Bounds lb)
        {
            Matrix4x4 m = r.transform.localToWorldMatrix;
            float sx = Mathf.Max(0.01f, new Vector3(m.m00, m.m10, m.m20).magnitude), sy = Mathf.Max(0.01f, new Vector3(m.m01, m.m11, m.m21).magnitude), sz = Mathf.Max(0.01f, new Vector3(m.m02, m.m12, m.m22).magnitude);
            return lb.extents + new Vector3(0.45f / sx, 0.45f / sy, 0.45f / sz);
        }

        /// <summary>CAM360H, test only: every renderer of the map whose box holds the point (WT_CAM360_WHY lines): what made a voxel there solid.</summary>
        public static void Explain(string scene, Vector3 p)
        {
            int n = 0;
            foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!Keep(r, scene)) continue;
                Bounds lb = r.GetComponent<MeshFilter>().sharedMesh.bounds;
                Vector3 c = r.transform.worldToLocalMatrix.MultiplyPoint3x4(p) - lb.center, ext = Ext(r, lb);
                if (Mathf.Abs(c.x) > ext.x || Mathf.Abs(c.y) > ext.y || Mathf.Abs(c.z) > ext.z) continue;
                string path = r.name; for (Transform t = r.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
                Bounds wb = r.bounds; var mf = r.GetComponent<MeshFilter>();
                Debug.Log("WT_CAM360_WHY at=" + p.x.ToString("0.0") + ":" + p.y.ToString("0.0") + ":" + p.z.ToString("0.0") + " " + path + " mesh=" + mf.sharedMesh.name + " verts=" + mf.sharedMesh.vertexCount
                    + " wbmin=" + wb.min.ToString("0.0") + " wbmax=" + wb.max.ToString("0.0") + " mat=" + (r.sharedMaterial != null ? r.sharedMaterial.name : "none"));
                n++;
            }
            Debug.Log("WT_CAM360_WHY_DONE at=" + p.x.ToString("0.0") + ":" + p.y.ToString("0.0") + ":" + p.z.ToString("0.0") + " n=" + n);
        }

        public static Cam360Set.VoxelGrid Build(string scene)
        {
            if (!Wants(scene)) return null;
            float t0 = Time.realtimeSinceStartup;
            float half = 145f;
            var pc = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            if (pc != null) half = Mathf.Clamp(Mathf.Max(100f, pc.bounds) + 45f, 60f, 160f);   // her walk bounds are set by the place a frame later: take at least Brasswick's 95
            int n = Mathf.CeilToInt(half * 2f);
            var g = new Cam360Set.VoxelGrid { scene = scene, x0 = -half, z0 = -half, cell = 1f, w = n, h = n, occ = new uint[n * n] };
            int used = 0, skipped = 0, hollowN = 0; long tests = 0;
            bool mask = Obstacle.MaskBlocked != null;   // the floor plan: without the place's walk mask nothing is taken as hollow (every column would look walkable)
            foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!Keep(r, scene)) { skipped++; continue; }
                Bounds wb = r.bounds, lb = r.GetComponent<MeshFilter>().sharedMesh.bounds;
                Matrix4x4 inv = r.transform.worldToLocalMatrix;
                Vector3 ext = Ext(r, lb);
                int i0 = Mathf.Max(0, Mathf.FloorToInt((wb.min.x - g.x0) / g.cell)), i1 = Mathf.Min(g.w - 1, Mathf.FloorToInt((wb.max.x - g.x0) / g.cell));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((wb.min.z - g.z0) / g.cell)), j1 = Mathf.Min(g.h - 1, Mathf.FloorToInt((wb.max.z - g.z0) / g.cell));
                int k0 = Mathf.Max(0, Mathf.FloorToInt(wb.min.y - Cam360Set.VoxelGrid.Base)), k1 = Mathf.Min(Cam360Set.VoxelGrid.Layers - 1, Mathf.FloorToInt(wb.max.y - Cam360Set.VoxelGrid.Base));
                bool hollow = false; float band = wb.max.y - Mathf.Max(BandMin, BandShare * wb.size.y);
                if (mask && wb.size.x >= HollowMinSide && wb.size.z >= HollowMinSide && wb.size.y >= HollowMinHeight)
                {
                    int all = 0, open = 0;
                    for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { all++; if (Walkable(g.x0 + (i + 0.5f) * g.cell, g.z0 + (j + 0.5f) * g.cell)) open++; }
                    hollow = all > 0 && open >= HollowMinOpen * all;
                    if (hollow) hollowN++;
                }
                bool any = false;
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        uint bits = 0;
                        bool topOnly = hollow && Walkable(g.x0 + (i + 0.5f) * g.cell, g.z0 + (j + 0.5f) * g.cell);
                        for (int k = k0; k <= k1; k++)
                        {
                            if (topOnly && Cam360Set.VoxelGrid.Base + k + 0.5f < band) continue;
                            Vector3 c = inv.MultiplyPoint3x4(new Vector3(g.x0 + (i + 0.5f) * g.cell, Cam360Set.VoxelGrid.Base + k + 0.5f, g.z0 + (j + 0.5f) * g.cell)) - lb.center;
                            tests++;
                            if (Mathf.Abs(c.x) <= ext.x && Mathf.Abs(c.y) <= ext.y && Mathf.Abs(c.z) <= ext.z) bits |= 1u << k;
                        }
                        if (bits != 0) { g.occ[i + j * g.w] |= bits; any = true; }
                    }
                if (any) used++;
            }
            Debug.Log("WT_CAM360_RUNTIME scene=" + scene + " half=" + half.ToString("0") + " used=" + used + " skipped=" + skipped + " hollow=" + hollowN + " mask=" + (mask ? 1 : 0) + " tests=" + tests + " ms=" + ((Time.realtimeSinceStartup - t0) * 1000f).ToString("0"));
            return g;
        }
    }
}
