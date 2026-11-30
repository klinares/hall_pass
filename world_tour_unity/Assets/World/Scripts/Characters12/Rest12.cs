using UnityEngine;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.0: a skeleton's rest pose, recorded once from a prefab by the editor builder (Char12Builder): the bone names, each bone's bind pose relative to the
    /// character's root (the SkinnedMeshRenderer sits on the root with an identity transform) and each joint's position in root space. The mesh builders place every
    /// shape from these positions, so the same code fits any rig with the same bone names.
    /// </summary>
    public sealed class Rest12 : ScriptableObject
    {
        public string[] names = new string[0];
        public Matrix4x4[] bind = new Matrix4x4[0];
        public Vector3[] pos = new Vector3[0];

        public int Index(string name)
        {
            for (int i = 0; i < names.Length; i++) if (names[i] == name) return i;
            return -1;
        }

        public Vector3 At(string name)
        {
            int i = Index(name);
            return i >= 0 ? pos[i] : Vector3.zero;
        }

        /// <summary>The bone transforms under <paramref name="root"/> in this rest's order (null for any that is missing).</summary>
        public Transform[] Find(Transform root)
        {
            var all = root.GetComponentsInChildren<Transform>(true);
            var o = new Transform[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                foreach (Transform t in all) if (t.name == names[i]) { o[i] = t; break; }
                if (o[i] == null) o[i] = root;   // a rig without this bone: its vertices (if any) stay with the root
            }
            return o;
        }
    }
}
