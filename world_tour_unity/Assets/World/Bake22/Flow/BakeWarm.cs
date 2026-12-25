using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WorldTour.World.Bake22
{
    /// <summary>
    /// BAKE22: the bench's materials are drawn once, tiny, in front of the room's camera while the screen is still covered, so their shaders are ready before the first step
    /// (a browser builds a shader at its first draw). Same renderer settings as the bench's parts, under the room's own lights. Every object made here is destroyed again.
    /// </summary>
    public static class BakeWarm
    {
        /// <summary>A black sheet over the game, as the door's fade is; it takes clicks. Under the "turn your iPad" card (600).</summary>
        public static GameObject Cover()
        {
            var go = new GameObject("Bake22Cover", typeof(RectTransform));
            go.layer = 5;
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 500;
            go.AddComponent<GraphicRaycaster>();
            var sheet = new GameObject("Black", typeof(RectTransform)); sheet.layer = 5;
            var rt = (RectTransform)sheet.transform; rt.SetParent(go.transform, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            sheet.AddComponent<Image>().color = Color.black;
            return go;
        }

        /// <summary>Draws each material for two frames and logs the time they took.</summary>
        public static IEnumerator Run(Camera cam, BakeBenchPlace place)
        {
            if (cam == null || place == null) { Debug.Log("B22_WARM none"); yield break; }
            float t0 = Time.realtimeSinceStartup;
            var root = new GameObject("Bake22Warm").transform;
            var seen = new HashSet<Material>();
            // the food, tool and topping meshes carry vertex colours and are drawn with the food material; the bench's plain boxes take the others
            Mesh food = BakeWire.Meshes != null ? BakeWire.Meshes.DoughBall() : null, box = Bench.BenchRig.Box();
            Draw(root, cam, seen, place.food, food != null ? food : box);
            foreach (Material m in new[] { place.dough, place.crust, place.butter, place.glaze, place.chocolate, place.cream, place.fruit, place.leaf, place.metal, place.wood, place.paper, place.flour })
                Draw(root, cam, seen, m, box);
            yield return null;
            yield return null;
            Debug.Log("B22_WARM materials=" + seen.Count + " ms=" + Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f));
            if (root != null) Object.Destroy(root.gameObject);
        }

        static void Draw(Transform root, Camera cam, HashSet<Material> seen, Material m, Mesh mesh)
        {
            if (m == null || mesh == null || !seen.Add(m)) return;
            var go = new GameObject("Warm");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // about 3 pixels across, side by side a metre in front of the camera
            float s = 0.004f / Mathf.Max(1e-4f, Mathf.Max(mesh.bounds.size.x, Mathf.Max(mesh.bounds.size.y, mesh.bounds.size.z)));
            go.transform.localScale = new Vector3(s, s, s);
            Transform c = cam.transform;
            go.transform.position = c.position + c.forward * Mathf.Max(1f, cam.nearClipPlane * 2f) + c.right * ((seen.Count - 7) * 0.008f) - go.transform.rotation * (mesh.bounds.center * s);
        }
    }
}
