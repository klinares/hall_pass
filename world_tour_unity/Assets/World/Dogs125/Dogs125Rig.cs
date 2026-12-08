using UnityEngine;

namespace WorldTour.World.Dogs125
{
    /// <summary>Makes a dog's objects: a root (with an empty Animator, so the battle view steps it aside like any character), the nine bones, and one skinned renderer on the shared mesh.</summary>
    public static class Dogs125Rig
    {
        public static void Populate(GameObject root, Dog125Model m, Material mat, out Transform[] bones, out SkinnedMeshRenderer smr)
        {
            root.AddComponent<Animator>();   // no controller: nothing animates; Gremlins13View finds characters by their Animator and steps them out of a battle circle
            var rig = new GameObject("Rig").transform;
            rig.SetParent(root.transform, false);
            bones = new Transform[Dog125Model.BoneCount];
            bones[Dog125Model.BRoot] = rig;
            int[] parent = { -1, 0, 1, 1, 3, 1, 1, 1, 1 };
            string[] names = { "Root", "Body", "Head", "Tail0", "Tail1", "LegFL", "LegFR", "LegBL", "LegBR" };
            for (int i = 1; i < Dog125Model.BoneCount; i++)
            {
                var t = new GameObject(names[i]).transform;
                t.SetParent(bones[parent[i]], false);
                t.localPosition = m.Pivot[i] - m.Pivot[parent[i]];
                bones[i] = t;
            }
            var body = new GameObject("Body125");
            body.transform.SetParent(root.transform, false);
            smr = body.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = m.Mesh;
            smr.sharedMaterial = mat;
            smr.bones = bones;
            smr.rootBone = rig;
            smr.quality = SkinQuality.Bone4;
            smr.updateWhenOffscreen = false;
            smr.localBounds = new Bounds(new Vector3(0f, m.Look.H * 0.6f, 0f), new Vector3(m.Length * 1.8f + 0.8f, m.Look.H * 2f, m.Length * 1.8f + 0.8f));
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            smr.receiveShadows = true;
        }
    }
}
