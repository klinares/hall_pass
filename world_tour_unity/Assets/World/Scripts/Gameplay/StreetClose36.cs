using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World.Gameplay
{
    /// <summary>BUILD36: the camera now turns all the way round, and the club, theater, arena and festival streets were built with their south side and both ends open.
    /// The street's own row of fronts is drawn three more times: across the south (behind the arrival camera) and across the two ends. Same meshes, materials and
    /// lightmaps, no colliders, no shadows: nothing new to download. Logs WT_STREET_CLOSE.</summary>
    public static class StreetClose36
    {
        public const string RootName = "StreetClose36";
        public const float South = -16f, End = 36f;

        public static bool Wants(string venue) { return venue == "club" || venue == "theater" || venue == "arena" || venue == "festival"; }

        public static void Apply(Scene scene, string venue)
        {
            if (!Wants(venue) || !scene.IsValid()) return;
            Transform hero = null;
            foreach (GameObject r in scene.GetRootGameObjects())
            {
                if (r.name == RootName) return;
                if (r.name == "World") hero = r.transform.Find("Street125_" + venue);
            }
            if (hero == null) { Debug.Log("WT_STREET_CLOSE venue=" + venue + " found=0"); return; }
            var root = new GameObject(RootName).transform;
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            // south, east end, west end: a turn about the middle of the street, then a push outwards
            var yaws = new[] { 180f, 90f, -90f };
            var moves = new[] { new Vector3(0f, 0f, South), new Vector3(End, 0f, 0f), new Vector3(-End, 0f, 0f) };
            int used = 0, batched = 0;
            foreach (MeshRenderer src in hero.GetComponentsInChildren<MeshRenderer>(false))
            {
                Bounds b = src.bounds;
                MeshFilter mf = src.GetComponent<MeshFilter>();
                if (!src.enabled || mf == null || mf.sharedMesh == null || b.max.y < 2.2f || b.min.z < 2f) continue;   // only what stands on the north side
                if (src.isPartOfStaticBatch) { batched++; continue; }
                for (int k = 0; k < yaws.Length; k++)
                {
                    Quaternion turn = Quaternion.Euler(0f, yaws[k], 0f);
                    var go = new GameObject(src.name);
                    go.transform.SetParent(root, false);
                    go.transform.SetPositionAndRotation(turn * src.transform.position + moves[k], turn * src.transform.rotation);
                    go.transform.localScale = src.transform.lossyScale;
                    go.layer = src.gameObject.layer;
                    go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterials = src.sharedMaterials;
                    r.lightmapIndex = src.lightmapIndex; r.lightmapScaleOffset = src.lightmapScaleOffset;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.lightProbeUsage = src.lightProbeUsage;
                }
                used++;
            }
            Debug.Log("WT_STREET_CLOSE venue=" + venue + " found=1 parts=" + used + " batched=" + batched);
        }
    }
}
